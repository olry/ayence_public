export const BLOCKS = [
  { n: 10, minutes: 12 },
  { n: 20, minutes: 24 },
  { n: 40, minutes: 48 },
  { n: 75, minutes: 90 },
]

export const DEFAULT_BLOCK = 1

const MINUTES_PER_QUESTION = 1.2

export interface Block {
  n: number
  minutes: number
  kind: number | 'all'
}

export function minutesFor(questions: number) {
  return Math.max(1, Math.round(questions * MINUTES_PER_QUESTION))
}

export function blocksFor(questions: number): Block[] {
  const fit: Block[] = BLOCKS.map((b, i) => ({ ...b, kind: i })).filter((b) => b.n <= questions)
  const largest = BLOCKS[BLOCKS.length - 1]!.n
  if (questions > 0 && questions < largest && !fit.some((b) => b.n === questions)) fit.push({ n: questions, minutes: minutesFor(questions), kind: 'all' })
  return fit
}
