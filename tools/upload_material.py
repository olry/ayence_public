#!/usr/bin/env python3
import json, mimetypes, os, sys, time, urllib.request, uuid

GATEWAY = os.environ.get("AYENCE_GATEWAY", "http://localhost:8080")
EMAIL = os.environ.get("AYENCE_EMAIL"); PASSWORD = os.environ.get("AYENCE_PASSWORD")
TOKEN = None

def call(method, path, body=None, data=None, content_type="application/json"):
    payload = json.dumps(body).encode() if body is not None else data
    headers = {"Content-Type": content_type}
    if TOKEN: headers["Authorization"] = f"Bearer {TOKEN}"
    req = urllib.request.Request(GATEWAY + path, data=payload, method=method, headers=headers)
    try:
        with urllib.request.urlopen(req) as r:
            return json.loads(r.read() or b"null")
    except urllib.error.HTTPError as e:
        sys.exit(f"{method} {path} -> {e.code}: {e.read().decode(errors='replace')}")

def login():
    global TOKEN
    if not (EMAIL and PASSWORD):
        sys.exit("set AYENCE_EMAIL and AYENCE_PASSWORD (a member of the course)")
    TOKEN = call("POST", "/api/identity/v1/login", {"email": EMAIL, "password": PASSWORD})["accessToken"]

def multipart(path):
    boundary = uuid.uuid4().hex
    name = os.path.basename(path)
    ctype = mimetypes.guess_type(name)[0] or "application/octet-stream"
    with open(path, "rb") as f:
        content = f.read()
    body = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{name}\"\r\n"
            f"Content-Type: {ctype}\r\n\r\n").encode() + content + f"\r\n--{boundary}--\r\n".encode()
    return body, f"multipart/form-data; boundary={boundary}"

def main(course_name, paths):
    login()
    course = next((c for c in call("GET", "/api/library/v1/courses") if c["name"] == course_name), None)
    if course is None:
        sys.exit(f"no course named '{course_name}' for this account")
    failed = 0
    for path in paths:
        body, ctype = multipart(path)
        f = call("POST", f"/api/material/v1/courses/{course['id']}/files", data=body, content_type=ctype)
        print(f"{f['fileName']}: {f['status']} ({f['bytes']} bytes)", end="", flush=True)
        for _ in range(240):
            if f["status"] in ("extracted", "failed"):
                break
            time.sleep(0.5)
            f = call("GET", f"/api/material/v1/files/{f['id']}")
        if f["status"] == "extracted":
            print(f" -> {f['pageCount']} pages")
        else:
            failed += 1
            print(f" -> {f['status']}: {f.get('error') or 'still running'}")
    return 1 if failed else 0

if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    sys.exit(main(sys.argv[1], sys.argv[2:]))
