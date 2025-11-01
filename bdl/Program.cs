using System.CommandLine;
using System.CommandLine.Invocation;
using System.IO;
using System.Linq;

// =====================
// ===== OPTIONS =======
// =====================

var languageOption = new Option<string[]>(
    name: "--language",
    description: "List of programming languages to include. Use 'all' to include all files.")
{
    IsRequired = true,
    AllowMultipleArgumentsPerToken = true
};
languageOption.AddAlias("-l");

var outputOption = new Option<FileInfo>(
    name: "--output",
    description: "Output file path and name")
{
    IsRequired = true
};
outputOption.AddAlias("-o");

var noteOption = new Option<bool>(
    name: "--note",
    description: "Include source file paths as comments in the bundle.");

var sortOption = new Option<string>(
    name: "--sort",
    description: "Sort files by 'name' (default) or 'type'. Default is 'name'.",
    getDefaultValue: () => "name");
sortOption.AddAlias("-s");

var removeEmptyLinesOption = new Option<bool>(
    name: "--remove-empty-lines",
    description: "Remove empty lines from code before adding to the bundle.");

var authorOption = new Option<string>(
    name: "--author",
    description: "Include the author's name as a comment at the top of the bundle.");

// =====================
// ===== COMMANDS ======
// =====================

// פונקציה שבודקת אם קובץ מתאים לשפה שנבחרה
bool IsValidFile(string file, string[] languages)
{
    if (languages.Contains("all", StringComparer.OrdinalIgnoreCase))
        return true;

    var extensionsByLang = new Dictionary<string, string[]>
    {
        { "cs", new[] { ".cs" } },
        { "java", new[] { ".java" } },
        { "py", new[] { ".py" } },
        { "js", new[] { ".js" } },
        { "html", new[] { ".html", ".htm" } }
    };

    foreach (var lang in languages)
    {
        if (extensionsByLang.ContainsKey(lang.ToLower()) &&
            extensionsByLang[lang.ToLower()].Contains(Path.GetExtension(file).ToLower()))
        {
            return true;
        }
    }
    return false;
}

// =====================
// ===== bundle ========
// =====================

var bundleCommand = new Command("bundle", "Bundle code files into a single file")
{
    languageOption, outputOption, noteOption, sortOption, removeEmptyLinesOption, authorOption
};




bundleCommand.SetHandler(
    (string[] language, FileInfo output, bool note, string sort, bool removeEmptyLines, string author) =>
    {
        try
        {


            var extensionsByLang = new Dictionary<string, string[]>
    {
        { "cs", new[] { ".cs" } },
        { "java", new[] { ".java" } },
        { "py", new[] { ".py" } },
        { "js", new[] { ".js" } },
        { "html", new[] { ".html", ".htm" } }
    };


            if (!language.All(l => extensionsByLang.ContainsKey(l.ToLower()) || l.Equals("all", StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine("❌ Invalid language option. Please specify a valid programming language or 'all'.");
                return;
            }


            var rootDir = Directory.GetCurrentDirectory();

            // קבלת רשימת כל הקבצים מלבד bin/debug וכדומה
            var allFiles = Directory.GetFiles(rootDir, "*.*", SearchOption.AllDirectories)
                .Where(file => !file.Contains("\\bin\\") && !file.Contains("\\obj\\") && !file.Contains("\\debug\\"))
                .Where(file => IsValidFile(file, language));

            // מיון הקבצים
            allFiles = sort.ToLower() == "type"
                ? allFiles.OrderBy(f => Path.GetExtension(f))
                : allFiles.OrderBy(f => Path.GetFileName(f));

            // יצירת קובץ ה-bundle
            using var stream = File.Create(output.FullName);
            using var writer = new StreamWriter(stream);

            // כתיבת מחבר בראש הקובץ
            if (!string.IsNullOrEmpty(author))
                writer.WriteLine($"// Author: {author}");

            writer.WriteLine($"// Created on {DateTime.Now}");
            writer.WriteLine("// ==========================================\n");

            // לולאה על כל הקבצים
            foreach (var file in allFiles)
            {
                var relativePath = Path.GetRelativePath(rootDir, file);

                if (note)
                    writer.WriteLine($"\n// Source: {relativePath}\n");

                var code = File.ReadAllText(file);

                if (removeEmptyLines)
                    code = string.Join('\n', code.Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)));

                writer.WriteLine(code);
                writer.WriteLine("\n// ---------- END OF FILE ----------\n");
            }

            Console.WriteLine($"✅ Bundle created successfully at: {output.FullName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error: {ex.Message}");
        }
    },
languageOption, outputOption, noteOption, sortOption, removeEmptyLinesOption, authorOption);


// =====================
// ===== create-rsp ====
// =====================

var createRspCommand = new Command("create-rsp", "Create a response file for the bundle command");

createRspCommand.SetHandler(() =>
{
    try
    {
        Console.WriteLine("Let's create a response (.rsp) file for your bundle command!");

        Console.Write("Enter languages (e.g. cs py js OR 'all'): ");
        var languages = Console.ReadLine();

        Console.Write("Enter output file name or full path: ");
        var output = Console.ReadLine();

        Console.Write("Include notes with file paths? (y/n): ");
        var note = Console.ReadLine()?.Trim().ToLower() == "y";

        Console.Write("Sort files by 'name' or 'type'? (default = name): ");
        var sort = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(sort)) sort = "name";

        Console.Write("Remove empty lines? (y/n): ");
        var removeEmpty = Console.ReadLine()?.Trim().ToLower() == "y";

        Console.Write("Author name (optional): ");
        var author = Console.ReadLine();

        Console.Write("Enter response file name (without extension): ");
        var rspName = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(rspName)) rspName = "bundle";

        // בניית תוכן הפקודה
        var rspContent =
$@"bundle --language {languages} --output ""{output}"" {(note ? "--note" : "")} --sort {sort} {(removeEmpty ? "--remove-empty-lines" : "")} {(string.IsNullOrEmpty(author) ? "" : $"--author \"{author}\"")}";

        // שמירת הקובץ
        var rspPath = Path.Combine(Directory.GetCurrentDirectory(), $"{rspName}.rsp");
        File.WriteAllText(rspPath, rspContent);

        Console.WriteLine($"✅ Response file created: {rspPath}");
        Console.WriteLine($"Run it using: dotnet run @\"{rspPath}\"");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error creating RSP file: {ex.Message}");
    }
});

// =====================
// ===== ROOT CMD ======
// =====================

var rootCommand = new RootCommand("Code Bundler CLI Tool");
rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);




// =====================
// ===== RUN ===========
// =====================


await rootCommand.InvokeAsync(args);
