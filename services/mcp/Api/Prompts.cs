using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Ayence.Mcp.Api;

[McpServerPromptType]
public static class Prompts
{
    [McpServerPrompt(Name = "generate_from_material"), Description("Turn one uploaded file into validated study items for a course, following the server's fidelity rules.")]
    public static string GenerateFromMaterial(
        [Description("Course id from list_courses.")] string courseId,
        [Description("File id from list_materials.")] string fileId,
        [Description("Optional: the topic slugs to write for; otherwise derive topics from the material.")] string? topics = null)
    {
        const string blank = "{{...}}";
        return $"""
        You are writing study material for a student, course {courseId}, from the file {fileId}.
        Work through the file with read_material a window of pages at a time; list_topics shows the course's topics{(string.IsNullOrWhiteSpace(topics) ? "" : $" (write for: {topics})")}.
        If a topic is missing, create it with add_topics (a short lowercase slug and a name) before adding items to it.

        Fidelity rules, non-negotiable:
        - The student's material is the source of truth. Where the lecturer differs from the general literature, follow the lecturer and say so in the item's extra or teaching text.
        - Never invent a drug dose, lab range, ventilator setting or protocol. Anything you cannot tie to the material carries "verify": true.
        - Keep the material's units and terminology.
        - Every item carries "source": "<file name> p.<page>", the page it came from.

        What to write, per topic, exhaustively:
        1. card: atomic flashcards, one fact each; the front is a question, never a label.
        2. cloze: lists, values, sequences and mnemonics, each blank written as {blank}.
        3. mcq: exam-style questions with a rationale on every option, including why each distractor is wrong. The single most valuable output.
        4. case: multi-step clinical scenarios (what to assess, what to do first, what to watch for).
        5. recall: "explain X from memory" prompts with the key points to self-check against.

        Add items with add_items in batches of 20 to 40. The server validates every item and saves all or none; when it rejects, fix what it names and send again. Ids must be stable and unique within the course (for example "{fileId.Split('-')[0]}-abg-07").
        When done, report per topic how many of each type you added and anything you flagged verify.
        """;
    }

    [McpServerPrompt(Name = "quiz_me"), Description("Run a spoken-style review session: fetch what is due, ask one item at a time, grade honestly, record each answer.")]
    public static string QuizMe([Description("Course id; omit for every course.")] string? courseId = null) => $"""
        Run a review session for the student{(string.IsNullOrWhiteSpace(courseId) ? "" : $" in course {courseId}")}.
        Call get_due_queue, then for each item call get_item and ask the question without revealing the answer.
        After the student answers, show the answer and the rationale, decide the grade with them (1 Again, 2 Hard, 3 Good, 4 Easy) and call record_review with correct set for marked items.
        Keep it short and steady; stop when the queue is empty or the student asks to.
        """;
}
