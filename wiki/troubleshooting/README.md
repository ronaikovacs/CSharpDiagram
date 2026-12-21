[← CSD wiki](../README.md)

# Troubleshooting and FAQ

## Something is wrong

| Problem | Try this |
|---|---|
| The `.csd` opens as text | Right-click the tab → **Reopen Editor With…** → **CSD Diagram**. |
| ".NET could not be installed" | Check the internet connection and click **Retry**, or install the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) yourself. |
| The diagram is grey and doesn't react | The text has a syntax error. Open the **Problems** panel (`Ctrl+Shift+M`), fix the line, and the diagram comes back. |
| The diagram stays empty when you open it | Close the tab and open the file again. |
| The diagram stops updating | Command Palette → **CSD: Restart Engine**. |
| A box or line is missing | It may be hidden: right-click the background (or the box) → **Show …**. For lines, see [How Relationships Are Drawn](../relationships/README.md#faq). |
| Edits are slow in a very large file | A known limit for files with hundreds of members; it is being worked on. Splitting the diagram into several `.csd` files helps. |
| In Visual Studio | See [CSD in Visual Studio](../visual-studio/README.md#if-it-doesnt-work). |
| Anything else | **View → Output**, choose **CSD** in the list, and include that log when you report the problem. |

## Questions

**Does CSD change my `.cs` files?**
No. It only reads them (*Create .csd*, *Add to Diagram*, *Update from Code*). Everything it writes goes into the `.csd`.

**Is a `.csd` file compiled?**
No. It's valid C# *syntax*, so editors colour it and Roslyn reads it, but it's never built. Missing bodies and unknown types are fine.

**Can I edit the text and the diagram at the same time?**
Yes. Both show the same document. Edit either one; the other follows. Undo works across both.

**What happens to my comments and formatting?**
They stay. A change on the canvas rewrites only the attribute or line it touches.

**Can I have several diagrams of the same code?**
Yes. Each `.csd` is one view. Make one per topic, each with its own selection of types and layout.

**Why are some properties lines and others text?**
A property whose type is a box in the same diagram is drawn as a line; the rest are text. See [How Relationships Are Drawn](../relationships/README.md).

**Can I show a property as text even though its type is in the diagram?**
Right-click its line → **No Edge**.

**How do I put a diagram into a README or wiki?**
**Export as SVG**, commit the `.svg`, and link it like an image. Or **Export as Mermaid**, *Copy to clipboard*, and paste it into a ` ```mermaid ` block: GitHub draws it, with its own layout.

**Which diagram types are supported?**
Class diagrams only.

**Is there a Visual Studio version?**
Yes, for Visual Studio 2026 (from version 1.1.0), with the same engine and diagrams. See [CSD in Visual Studio](../visual-studio/README.md).

**Where are the exact rules of the format?**
In the specification: [csd-syntax.md](../../docs/csd-syntax.md).
