import { BRAND } from '@/shared/brand'
import type { Topic } from '@/shared/types'

export function generationPrompt(courseName: string, topics: Topic[], fileNames: string[]) {
  const topicList = topics.length ? topics.map((t) => `- ${t.slug}: ${t.name}`).join('\n') : '- (none yet: propose topics as {"id": "slug", "name": "Name"} in a "topics" array)'
  const files = fileNames.length ? fileNames.map((f) => `- ${f}`).join('\n') : '- (attach the lecture file to this conversation)'
  return `You are writing study material for the course "${courseName}" in ${BRAND.name}, from the student's own lecture material.

Material to read:
${files}

Topics (use the slug as "topic" on every item):
${topicList}

Fidelity rules, non-negotiable:
- The student's material is the source of truth. Where the lecturer differs from the general literature, follow the lecturer and say so in "extra" or "teaching".
- Never invent a drug dose, lab range, ventilator setting or protocol. Anything you cannot tie to the material carries "verify": true.
- Keep the material's units and terminology.
- Every item carries "source": "<file name> p.<page>".

What to write, per topic, exhaustively:
1. card: atomic flashcards, one fact each; "front" is a question, never a label; "back" the answer; "extra" optional.
2. cloze: "text" with each blank as {{...}}, for lists, values, sequences, mnemonics.
3. mcq: "stem", "options": [{"text", "correct": true|false, "rationale"}] with a rationale on every option, including why each distractor is wrong; "teaching" the takeaway; "selectAll" only for select-all questions.
4. case: "scenario", optional "vitals" {}, "steps": [{"prompt", "options"?, "answer", "rationale"}].
5. recall: "prompt" and "keyPoints": [...].

Every item also has "id" (stable, unique in the course, e.g. "abg-07"), "type", "topic", "tags" (array), "source".

Answer with one JSON object and nothing else:
{"topics": [{"id": "slug", "name": "Name", "blurb": ""}], "items": [ ...items... ]}`
}
