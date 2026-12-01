#!/usr/bin/env python3
import json, os, re, sys, urllib.request

GATEWAY = os.environ.get("AYENCE_GATEWAY", "http://localhost:8080")
EMAIL = os.environ.get("AYENCE_EMAIL"); PASSWORD = os.environ.get("AYENCE_PASSWORD")
TOKEN = None

def call(method, path, body=None):
    data = json.dumps(body).encode() if body is not None else None
    headers = {"Content-Type": "application/json"}
    if TOKEN: headers["Authorization"] = f"Bearer {TOKEN}"
    req = urllib.request.Request(GATEWAY + path, data=data, method=method, headers=headers)
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read() or b"null")

def login():
    global TOKEN
    if not (EMAIL and PASSWORD):
        sys.exit("set AYENCE_EMAIL and AYENCE_PASSWORD (the account that owns the course)")
    TOKEN = call("POST", "/api/identity/v1/login", {"email": EMAIL, "password": PASSWORD})["accessToken"]

def main(path, name):
    login()
    raw = open(path, encoding="utf-8").read()
    m = re.search(r"window\.STUDY_DATA\s*=\s*(.*?);?\s*$", raw, re.S)
    bundle = json.loads(m.group(1) if m else raw)

    course = next((c for c in call("GET", "/api/library/v1/courses") if c["name"] == name), None)
    if course is None:
        meta = bundle.get("meta", {})
        course = call("POST", "/api/library/v1/courses", {
            "name": name, "subject": meta.get("subject", ""), "curriculum": meta.get("curriculum", ""),
            "units": meta.get("units", ""), "examStyle": meta.get("examStyle", "")})
        print(f"created course {course['id']}")
    else:
        print(f"using course {course['id']}")

    payload = {"topics": bundle["topics"], "notes": bundle.get("notes", []), "items": bundle["items"]}
    result = call("POST", f"/api/library/v1/courses/{course['id']}/import", payload)
    print(f"topics {result['topics']} · notes {result['notes']} · items {result['items']}")
    for r in result.get("rejected", []):
        print(f"  rejected [{r['index']}] {r.get('id')}: {'; '.join(r['errors'])}")
    return 1 if result.get("rejected") else 0

if __name__ == "__main__":
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1], sys.argv[2]))
