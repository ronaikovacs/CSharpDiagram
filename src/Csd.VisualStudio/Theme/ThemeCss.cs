using System.Globalization;
using System.Text;

namespace Csd.VisualStudio.Theme;

/// <summary>One canvas colour variable and its value as RGBA bytes.</summary>
public readonly record struct CssColor(string Variable, byte R, byte G, byte B, byte A);

/// <summary>Builds the script that sets the canvas's <c>--vscode-*</c> variables from Visual Studio colours (T-0135).</summary>
public static class ThemeCss
{
    /// <summary>The variables the canvas and the webview use (all of them, from <c>packages/canvas</c> and <c>packages/vscode</c>).</summary>
    public static readonly string[] Variables =
    [
        "--vscode-editor-background", "--vscode-editor-foreground", "--vscode-descriptionForeground", "--vscode-errorForeground",
        "--vscode-focusBorder", "--vscode-contrastBorder", "--vscode-contrastActiveBorder",
        "--vscode-editorWidget-background", "--vscode-editorWidget-border", "--vscode-editorWarning-background", "--vscode-editorWarning-border",
        "--vscode-button-background", "--vscode-button-foreground", "--vscode-button-border",
        "--vscode-button-secondaryBackground", "--vscode-button-secondaryForeground",
        "--vscode-input-background", "--vscode-input-foreground", "--vscode-input-border",
        "--vscode-inputValidation-errorBackground", "--vscode-inputValidation-errorForeground", "--vscode-inputValidation-errorBorder",
        "--vscode-menu-background", "--vscode-menu-foreground", "--vscode-menu-border",
        "--vscode-menu-selectionBackground", "--vscode-menu-selectionForeground", "--vscode-menu-separatorBackground",
        "--vscode-toolbar-activeBackground",
    ];

    /// <summary>
    /// The script; only known variable names and numbers go into it, so nothing from outside can be injected.
    /// Any transparent colour (also one Visual Studio returns) clears the variable, so the canvas's own fallback applies.
    /// </summary>
    public static string Script(IEnumerable<CssColor> colors)
    {
        var known = new HashSet<string>(Variables, StringComparer.Ordinal);
        var script = new StringBuilder("(s=>{");
        foreach (var c in colors)
        {
            if (!known.Contains(c.Variable))
            {
                throw new ArgumentException($"Unknown canvas variable {c.Variable}.", nameof(colors));
            }

            script.Append(c.A == 0
                ? $"s.removeProperty('{c.Variable}');"
                : string.Format(CultureInfo.InvariantCulture, "s.setProperty('{0}','rgba({1},{2},{3},{4:0.###})');", c.Variable, c.R, c.G, c.B, c.A / 255.0));
        }

        return script.Append("})(document.documentElement.style);").ToString();
    }
}
