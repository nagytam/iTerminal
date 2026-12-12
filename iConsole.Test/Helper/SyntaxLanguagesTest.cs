using iConsole.Display;
using iConsole.Helper;
using iConsole.Services;
using iTerminal.Application.Formats.Services;

namespace iConsole.Test.Helper;

/// <summary>Each built-in language colours its own keywords, strings, comments and numbers, and nothing else.</summary>
[TestClass]
public class SyntaxLanguagesTest
{
    /// <summary>One file per built-in language, so the coverage test can tell whether a new language has no sample.</summary>
    private static readonly string[] SampleFiles =
    [
        "x.kt", "x.ts", "x.cs", "x.java", "x.c", "x.cpp", "x.go", "x.rs", "x.js", "x.ps1", "x.py", "x.sh", "x.yml", "x.toml",
        "x.ini", "x.env", "x.properties", "x.sql", "x.html", "x.json", ".gitignore", "x.bat", "x.lua", "x.r", "x.pl",
        "x.php", "x.vb", "x.fs", "x.rb", "Dockerfile", "x.log", "x.cob", "x.f90", "x.asm", "x.m", "x.swift", "x.dart", "x.pas",
        "x.dpr", "x.tsql", "x.plsql", "x.pgsql", "x.mysql", "x.lisp", "x.pro", "x.bas", "x.m2", "x.adb", "x.lean",
        "x.tex", "x.bib", "x.wl", "x.mtx", "x.jl", "x.gp", "x.sshconfig", "x.headers", "x.patch",
    ];

    /// <summary>The colour test helper: every span of <paramref name="line"/>, as (text, kind).</summary>
    private static List<(string Text, SyntaxKind Kind)> Spans(string file, string line)
    {
        SyntaxLanguage language = SyntaxHighlighter.ForFile(file)!;
        List<SyntaxSpan> spans = [];
        SyntaxHighlighter.Tokenize(language, line, false, spans);
        return spans.Select(s => (line.Substring(s.Start, s.Length), s.Kind)).ToList();
    }

    [Timeout(60_000)]
    [TestMethod]
    public void EveryBuiltInLanguage_HasASampleFile()
    {
        var service = new SyntaxHighlightingService();
        HashSet<string> covered = SampleFiles.Select(f => service.FindByFile(f)!.Name).ToHashSet();

        CollectionAssert.AreEquivalent(
            service.Languages.Select(l => l.Name).ToList(),
            covered.ToList(),
            "a new language needs a sample file in SampleFiles and a row in ColoursItsOwnRules");
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.patch", "diff --git a/x.cs b/x.cs", SyntaxKind.Keyword)]
    [DataRow("x.patch", "index 1a2b3c..4d5e6f 100644", SyntaxKind.Keyword)]
    [DataRow("x.patch", "--- a/x.cs", SyntaxKind.Keyword)]
    [DataRow("x.patch", "+++ b/x.cs", SyntaxKind.Keyword)]
    [DataRow("x.patch", "@@ -1,2 +1,2 @@ class X", SyntaxKind.Keyword)]
    [DataRow("x.diff", "new file mode 100644", SyntaxKind.Keyword)]
    [DataRow("x.patch", "+int added = 1;", SyntaxKind.Added)]
    [DataRow("x.patch", "-int removed = 1;", SyntaxKind.Removed)]
    [DataRow("x.patch", "\\ No newline at end of file", SyntaxKind.Comment)]
    public void Diff_ColoursTheWholeLineByItsPrefix(string file, string line, SyntaxKind kind)
    {
        Assert.AreEqual("Diff", SyntaxHighlighter.ForFile(file)!.Name);
        var spans = Spans(file, line);

        Assert.AreEqual(1, spans.Count, "a diff line is one span, the whole line");
        Assert.AreEqual(line, spans[0].Text);
        Assert.AreEqual(kind, spans[0].Kind);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Diff_LeavesContextLinesPlain()
    {
        Assert.AreEqual(0, Spans("x.patch", " unchanged context").Count);
        Assert.AreEqual(0, Spans("x.patch", "").Count);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Diff_IsNamedByAliasAndPaletteColoursAddedAndRemoved()
    {
        var service = new SyntaxHighlightingService();

        Assert.AreEqual("Diff", service.FindByName("diff")!.Name);
        Assert.AreEqual("Diff", service.FindByName("patch")!.Name);
        Assert.AreEqual(SyntaxPalette.Default.Added, SyntaxPalette.Default.ColorOf(SyntaxKind.Added, Color.White));
        Assert.AreEqual(SyntaxPalette.Default.Removed, SyntaxPalette.Default.ColorOf(SyntaxKind.Removed, Color.White));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.kt", "const x = \"s\"; // c", "const", "\"s\"", "// c", "C-like")]
    [DataRow("x.ts", "const x = \"s\"; // c", "const", "\"s\"", "// c", "TypeScript")]
    [DataRow("x.cs", "return \"s\"; // c", "return", "\"s\"", "// c", "C#")]
    [DataRow("x.java", "return \"s\"; // c", "return", "\"s\"", "// c", "Java")]
    [DataRow("x.c", "return \"s\"; /* c */", "return", "\"s\"", "/* c */", "C")]
    [DataRow("x.cpp", "return \"s\"; // c", "return", "\"s\"", "// c", "C++")]
    [DataRow("x.go", "func f() { return \"s\" } // c", "func", "\"s\"", "// c", "Go")]
    [DataRow("x.rs", "fn f() { let x = \"s\"; } // c", "fn", "\"s\"", "// c", "Rust")]
    [DataRow("x.js", "const a = 'x'; // c", "const", "'x'", "// c", "JavaScript")]
    [DataRow("x.ps1", "if ($a) { Write-Host 'x' } # c", "Write-Host", "'x'", "# c", "PowerShell")]
    [DataRow("x.py", "def f(): return 'x'  # c", "def", "'x'", "# c", "Python")]
    [DataRow("x.rb", "unless ready; puts 'x'; end # c", "unless", "'x'", "# c", "Ruby")]
    [DataRow("x.sh", "if [ -f x ]; then echo \"x\"; fi # c", "then", "\"x\"", "# c", "Shell")]
    [DataRow("x.yml", "name: \"x\" # c", "name", "\"x\"", "# c", "YAML")]
    [DataRow("x.toml", "name = \"x\" # c", "name", "\"x\"", "# c", "TOML")]
    [DataRow("x.ini", "key = \"x\" ; c", "key", "\"x\"", "; c", "INI")]
    [DataRow("x.env", "KEY=value", "KEY", null, null, "Dotenv")]
    [DataRow("x.properties", "key=value", "key", null, null, "Properties")]
    [DataRow("x.jl", "function f() return \"x\" end # c", "function", "\"x\"", "# c", "Julia")]
    [DataRow("x.gp", "set title \"x\" # c", "set", "\"x\"", "# c", "Gnuplot")]
    [DataRow("x.sshconfig", "HostName \"x\" # c", "HostName", "\"x\"", "# c", "SSH")]
    [DataRow("x.headers", "Subject: \"x\"", "Subject", "\"x\"", null, "Email headers")]
    [DataRow("x.sql", "SELECT \"a\" FROM t -- c", "SELECT", "\"a\"", "-- c", "SQL")]
    [DataRow("x.html", "<a href=\"x\"><!-- c --></a>", null, "\"x\"", "<!-- c -->", "Markup")]
    [DataRow("x.json", "{\"a\": true}", "true", "\"a\"", null, "JSON")]
    [DataRow(".gitignore", "# c", null, null, "# c", "Config")]
    [DataRow("x.bat", "echo \"x\"", "echo", "\"x\"", null, "Batch")]
    [DataRow("x.bat", "rem c", null, null, "rem c", "Batch")]
    [DataRow("x.cmd", "setlocal enabledelayedexpansion", "setlocal", null, null, "Batch")]
    [DataRow("x.lua", "local x = \"s\" -- c", "local", "\"s\"", "-- c", "Lua")]
    [DataRow("x.r", "x <- TRUE # c", "TRUE", null, "# c", "R")]
    [DataRow("x.pl", "my $x = \"s\"; # c", "my", "\"s\"", "# c", "Perl")]
    [DataRow("x.php", "<?php echo \"s\"; // c", "echo", "\"s\"", "// c", "PHP")]
    [DataRow("x.cob", "       MOVE \"s\" TO WS-NAME. *> c", "MOVE", "\"s\"", "*> c", "COBOL")]
    [DataRow("x.f90", "x = 'it''s' ! c", null, "'it''s'", "! c", "FORTRAN")]
    [DataRow("x.lisp", "(defun f (x) \"s\") ; c", "defun", "\"s\"", "; c", "LISP")]
    [DataRow("x.pro", "p(X) :- is(X, 1), write('s'). % c", "is", "'s'", "% c", "Prolog")]
    [DataRow("x.bas", "PRINT \"s\" ' c", "PRINT", "\"s\"", "' c", "BASIC")]
    [DataRow("x.bas", "rem c", null, null, "rem c", "BASIC")]
    [DataRow("x.m2", "x := 1 (* c *) END", "END", null, "(* c *)", "Modula-2")]
    [DataRow("x.adb", "procedure P is begin null; end P; -- c", "procedure", null, "-- c", "Ada")]
    [DataRow("x.tex", "\\begin{document} % c", "begin", null, "% c", "LaTeX")]
    [DataRow("x.tex", "\\section{A} \\label{s} $x$", "section", null, null, "LaTeX")]
    [DataRow("x.bib", "@article{k, title = {T}, % c", "title", null, null, "BibTeX")]
    [DataRow("x.bib", "  author = \"Knuth\", % c", "author", "\"Knuth\"", "% c", "BibTeX")]
    [DataRow("x.wl", "f[x_] := Module[{a}, a] (* c *)", "Module", null, "(* c *)", "Mathematica")]
    [DataRow("x.wl", "Print[\"s\\\"q\"] (* c *)", "Print", "\"s\\\"q\"", "(* c *)", "Mathematica")]
    [DataRow("x.mtx", "%%MatrixMarket matrix coordinate real general", null, null, "%%MatrixMarket matrix coordinate real general", "Matrix Market")]
    [DataRow("x.mtx", "4 4 6", null, null, null, "Matrix Market")]
    [DataRow("x.lean", "theorem t : 1 + 1 = 2 := by rfl -- c", "theorem", null, "-- c", "Lean")]
    [DataRow("x.lean", "/-- doc -/ def s := \"x\"", "def", "\"x\"", "/-- doc -/", "Lean")]
    [DataRow("x.asm", "mov rax, 1 ; c", "mov", null, "; c", "Assembly")]
    [DataRow("x.s", "    ldr x0, [sp] // c", "ldr", null, "// c", "Assembly")]
    [DataRow("x.vb", "Dim x As String = \"s\" ' c", "Dim", "\"s\"", "' c", "Visual Basic")]
    [DataRow("x.fs", "let x = \"s\" // c", "let", "\"s\"", "// c", "F#")]
    [DataRow("x.r", "f <- function() return('s') # c", "function", "'s'", "# c", "R")]
    [DataRow("x.m", "if x, disp(\"s\"), end % c", "if", "\"s\"", "% c", "MATLAB")]
    [DataRow("x.swift", "let x = \"s\" // c", "let", "\"s\"", "// c", "Swift")]
    [DataRow("x.dart", "final x = 's'; // c", "final", "'s'", "// c", "Dart")]
    [DataRow("x.pas", "begin WriteLn('s') end { c }", "begin", "'s'", "{ c }", "Pascal")]
    [DataRow("x.dpr", "var s: string = 's'; // c", "var", "'s'", "// c", "Delphi")]
    [DataRow("x.tsql", "DECLARE @n INT = 1; SELECT N'it''s' -- c", "DECLARE", "'it''s'", "-- c", "T-SQL")]
    [DataRow("x.plsql", "BEGIN RAISE; END; -- c", "BEGIN", null, "-- c", "PL/SQL")]
    [DataRow("x.pgsql", "SELECT 'a' ILIKE 'b' RETURNING x; -- c", "ILIKE", "'a'", "-- c", "PostgreSQL")]
    [DataRow("x.mysql", "SELECT \"a\" FROM `t` # c", "SELECT", "\"a\"", "# c", "MySQL")]
    [DataRow("x.log", "2026-03-01 INFO \"x\" failed", "INFO", "\"x\"", null, "Log")]
    [DataRow("Dockerfile", "RUN echo \"x\" # c", "RUN", "\"x\"", "# c", "Build file")]
    public void ColoursItsOwnRules(string file, string line, string? keyword, string? text, string? comment, string language)
    {
        var spans = Spans(file, line);

        Assert.AreEqual(language, SyntaxHighlighter.ForFile(file)!.Name);
        if (keyword is not null)
        {
            CollectionAssert.Contains(spans, (keyword, SyntaxKind.Keyword));
        }

        if (text is not null)
        {
            CollectionAssert.Contains(spans, (text, SyntaxKind.String));
        }

        if (comment is not null)
        {
            CollectionAssert.Contains(spans, (comment, SyntaxKind.Comment));
        }
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.php", "$class = $this;", "class")]
    [DataRow("x.php", "$echo = 1;", "echo")]
    [DataRow("x.pl", "my @keys = %values;", "keys")]
    [DataRow("x.pl", "my @keys = %values;", "values")]
    [DataRow("x.ps1", "$process = 1", "process")]
    [DataRow("x.sh", "echo $then", "then")]
    [DataRow("x.rb", "@class = $end", "class")]
    [DataRow("x.rb", "@class = $end", "end")]
    public void AVariableNamedLikeAKeyword_IsNotColouredAsOne(string file, string line, string name)
    {
        CollectionAssert.DoesNotContain(Spans(file, line), (name, SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.ts")]
    [DataRow("x.tsx")]
    public void TypeScript_ColoursItsOwnKeywordsInsteadOfCOnlyWords(string file)
    {
        var spans = Spans(file, "type T = unknown; value satisfies T; interface Producer<out T> {} typedef struct");

        CollectionAssert.Contains(spans, ("type", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("unknown", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("satisfies", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("out", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("typedef", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("struct", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TypeScript_BlockCommentContinuesAcrossLines()
    {
        SyntaxLanguage language = SyntaxHighlighter.ForFile("x.ts")!;
        List<SyntaxSpan> spans = [];

        Assert.IsTrue(SyntaxHighlighter.Tokenize(language, "/* start", false, spans));
        spans.Clear();
        Assert.IsFalse(SyntaxHighlighter.Tokenize(language, "end */ type", true, spans));
        CollectionAssert.Contains(spans, new SyntaxSpan(0, 6, SyntaxKind.Comment));
        CollectionAssert.Contains(spans, new SyntaxSpan(7, 4, SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Ruby_UsesCaseSensitiveRubyKeywordsRatherThanPythonKeywords()
    {
        var spans = Spans("x.rb", "unless ready; elsif done; end; elif; None; UNLESS");

        CollectionAssert.Contains(spans, ("unless", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("elsif", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("end", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("elif", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("None", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("UNLESS", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Cobol_IsCaseInsensitive_AndHyphenatedNamesAreOneWord()
    {
        var spans = Spans("x.cob", "perform until ws-eof end-perform ws-eof-flag");

        CollectionAssert.Contains(spans, ("perform", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("until", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("end-perform", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("ws", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(spans, ("eof", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.cob", "MOVE 1 TO x"), ("MOVE", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.cob", "move 1 to x"), ("move", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Cobol_DoubledQuoteStaysInsideALiteral_AndAStarGreaterThanStartsAComment()
    {
        var spans = Spans("x.cob", "DISPLAY 'it''s' *> say it");

        CollectionAssert.Contains(spans, ("'it''s'", SyntaxKind.String));
        CollectionAssert.Contains(spans, ("*> say it", SyntaxKind.Comment));
        CollectionAssert.DoesNotContain(Spans("x.cob", "COMPUTE x = y * 2"), ("*", SyntaxKind.Comment));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Fortran_IsCaseInsensitive_AndColoursItsNumbersAndLogicalConstants()
    {
        var spans = Spans("x.f90", "IF (done .EQV. .TRUE.) THEN ! go");

        CollectionAssert.Contains(spans, ("IF", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("THEN", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("TRUE", SyntaxKind.Keyword));
        CollectionAssert.Contains(spans, ("! go", SyntaxKind.Comment));
        CollectionAssert.Contains(Spans("x.f90", "x = 1.0d0 + 2.5_dp"), ("1.0d0", SyntaxKind.Number));
        CollectionAssert.Contains(Spans("x.f90", "x = 1.0d0 + 2.5_dp"), ("2.5_dp", SyntaxKind.Number));
        CollectionAssert.DoesNotContain(Spans("x.f90", "x = 1"), ("x", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Lisp_IsCaseInsensitive_HyphenatedNamesAreOneWord_AndBlockCommentsSpanLines()
    {
        CollectionAssert.Contains(Spans("x.lisp", "(DEFUN make-instance () (LET ((x 1)))"), ("DEFUN", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.lisp", "(DEFUN make-instance () (LET ((x 1)))"), ("LET", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(Spans("x.lisp", "(defun make-let ())"), ("let", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.lisp", "(list 1.5d0)"), ("1.5d0", SyntaxKind.Number));

        // A block comment that starts on one line is still open on the next, and its close ends the comment mid-line.
        SyntaxLanguage lisp = SyntaxHighlighter.ForFile("x.lisp")!;
        var first = new List<SyntaxSpan>();
        Assert.IsTrue(SyntaxHighlighter.Tokenize(lisp, "#| start", false, first));

        var second = new List<SyntaxSpan>();
        Assert.IsFalse(SyntaxHighlighter.Tokenize(lisp, "defun inside |# defun", true, second));
        var coloured = second.Select(s => ("defun inside |# defun".Substring(s.Start, s.Length), s.Kind)).ToList();
        CollectionAssert.Contains(coloured, ("defun inside |#", SyntaxKind.Comment));
        CollectionAssert.Contains(coloured, ("defun", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Prolog_VariablesAreNeverKeywords_AndDoubledQuotesStayInsideAtoms()
    {
        CollectionAssert.Contains(Spans("x.pro", "append(X, Y, Z)"), ("append", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(Spans("x.pro", "p(Is, Write)"), ("Is", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(Spans("x.pro", "p(Write)"), ("Write", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.pro", "writeln('it''s')"), ("'it''s'", SyntaxKind.String));
        CollectionAssert.Contains(Spans("x.pro", "p :- true. /* c */ q"), ("/* c */", SyntaxKind.Comment));
        CollectionAssert.Contains(Spans("x.pro", "X = 1.5e3"), ("1.5e3", SyntaxKind.Number));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.lisp", "LISP")]
    [DataRow("x.LSP", "LISP")]
    [DataRow("x.cl", "LISP")]
    [DataRow("x.asd", "LISP")]
    [DataRow("x.el", "LISP")]
    [DataRow("x.scm", "LISP")]
    [DataRow("x.pro", "Prolog")]
    [DataRow("x.prolog", "Prolog")]
    [DataRow("x.bas", "BASIC")]
    [DataRow("x.BI", "BASIC")]
    [DataRow("x.vb", "Visual Basic")]
    [DataRow("x.m2", "Modula-2")]
    [DataRow("x.MI", "Modula-2")]
    [DataRow("x.adb", "Ada")]
    [DataRow("x.ads", "Ada")]
    [DataRow("x.ada", "Ada")]
    [DataRow("x.lean", "Lean")]
    [DataRow("x.LEAN", "Lean")]
    [DataRow("x.tex", "LaTeX")]
    [DataRow("x.sty", "LaTeX")]
    [DataRow("x.bib", "BibTeX")]
    [DataRow("x.wl", "Mathematica")]
    [DataRow("x.nb", "Mathematica")]
    [DataRow("x.mtx", "Matrix Market")]
    [DataRow("x.ipynb", "JSON")]
    public void LispPrologAndBasic_HaveTheirOwnExtensions(string file, string expected)
    {
        Assert.AreEqual(expected, SyntaxHighlighter.ForFile(file)!.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.cob", "COBOL")]
    [DataRow("x.CBL", "COBOL")]
    [DataRow("x.cpy", "COBOL")]
    [DataRow("x.f", "FORTRAN")]
    [DataRow("x.F90", "FORTRAN")]
    [DataRow("x.for", "FORTRAN")]
    [DataRow("x.f77", "FORTRAN")]
    [DataRow("x.asm", "Assembly")]
    [DataRow("x.S", "Assembly")]
    [DataRow("x.nasm", "Assembly")]
    public void CobolAndFortran_HaveTheirOwnExtensions(string file, string expected)
    {
        Assert.AreEqual(expected, SyntaxHighlighter.ForFile(file)!.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("example.cob", "COBOL", "IDENTIFICATION", "PERFORM")]
    [DataRow("example.f90", "FORTRAN", "program", "implicit")]
    [DataRow("example.lisp", "LISP", "defun", "let")]
    [DataRow("example.pro", "Prolog", "findall", "format")]
    [DataRow("example.bas", "BASIC", "PRINT", "GOSUB")]
    [DataRow("example.s", "Assembly", "ldr", "bl")]
    [DataRow("example.m2", "Modula-2", "MODULE", "PROCEDURE")]
    [DataRow("example.adb", "Ada", "procedure", "begin")]
    [DataRow("example.py", "Python", "import", "def")]
    [DataRow("example.php", "PHP", "class", "function")]
    [DataRow("example.asm", "Assembly", "section", "syscall")]
    [DataRow("example.sql", "SQL", "CREATE", "GROUP")]
    [DataRow("example.r", "R", "function", "repeat")]
    [DataRow("example.m", "MATLAB", "function", "end")]
    [DataRow("example.swift", "Swift", "struct", "guard")]
    [DataRow("example.dart", "Dart", "class", "final")]
    [DataRow("example.pas", "Pascal", "program", "begin")]
    [DataRow("example.dpr", "Delphi", "class", "try")]
    [DataRow("example.vb", "Visual Basic", "Module", "Sub")]
    [DataRow("example.fs", "F#", "let", "match")]
    [DataRow("example.tsql", "T-SQL", "DECLARE", "BEGIN")]
    [DataRow("example.plsql", "PL/SQL", "PROCEDURE", "LOOP")]
    [DataRow("example.pgsql", "PostgreSQL", "RETURNING", "WITH")]
    [DataRow("example.mysql", "MySQL", "AUTO_INCREMENT", "DELIMITER")]
    public void SampleFiles_ShowTheirKeywordsAndStrings(string sample, string language, string keyword, string otherKeyword)
    {
        string path = iConsole.Test.Common.SampleFiles.Path(sample);
        SyntaxLanguage? found = SyntaxHighlighter.ForFile(path);
        Assert.AreEqual(language, found!.Name);

        var kinds = new List<(string Text, SyntaxKind Kind)>();
        bool inComment = false;
        foreach (string line in File.ReadAllLines(path))
        {
            List<SyntaxSpan> spans = [];
            inComment = SyntaxHighlighter.Tokenize(found, line, inComment, spans);
            kinds.AddRange(spans.Select(s => (line.Substring(s.Start, s.Length), s.Kind)));
        }

        CollectionAssert.Contains(kinds, (keyword, SyntaxKind.Keyword), $"{sample} should colour {keyword}");
        CollectionAssert.Contains(kinds, (otherKeyword, SyntaxKind.Keyword));
        Assert.IsTrue(kinds.Any(k => k.Kind == SyntaxKind.String), $"{sample} should have a string");
        Assert.IsTrue(kinds.Any(k => k.Kind == SyntaxKind.Comment), $"{sample} should have a comment");
        Assert.IsTrue(kinds.Any(k => k.Kind == SyntaxKind.Number), $"{sample} should have a number");
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Php_IsCaseInsensitive_LikeThePhpLanguage()
    {
        CollectionAssert.Contains(Spans("x.php", "ECHO \"s\";"), ("ECHO", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Perl_ColoursAPlainHashKeyWordLikeAKeyword_OnlyAfterASigilItIsAName()
    {
        // "keys" is a Perl builtin; after @ it names a variable, so it is not a keyword.
        CollectionAssert.DoesNotContain(Spans("x.pl", "@keys"), ("keys", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.pl", "keys %h"), ("keys", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Sql_KeepsADoubledQuoteInsideTheString_AndColoursBacktickNames()
    {
        CollectionAssert.Contains(Spans("x.sql", "select 'it''s' from t"), ("'it''s'", SyntaxKind.String));
        CollectionAssert.Contains(Spans("x.sql", "select `a b` from t"), ("`a b`", SyntaxKind.String));
        CollectionAssert.Contains(Spans("x.psql", "WITH r AS (SELECT 1) SELECT * FROM r"), ("WITH", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void R_ColoursNumbersAndSuffixedNumbers()
    {
        CollectionAssert.Contains(Spans("x.r", "x <- 10L + 2.5"), ("10L", SyntaxKind.Number));
        CollectionAssert.Contains(Spans("x.r", "x <- 2.5"), ("2.5", SyntaxKind.Number));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.ps1")]
    [DataRow("x.py")]
    [DataRow("x.go")]
    [DataRow("x.java")]
    [DataRow("x.rb")]
    [DataRow("x.cpp")]
    public void DecimalNumbers_IncludeSignedExponentsButNotFollowingOperators(string file)
    {
        List<string> numbers = Spans(file, "1e-3+4 1.5E+6-7 1e3 12 0x1e-3 1e-foo 1e3e-4")
            .Where(s => s.Kind == SyntaxKind.Number)
            .Select(s => s.Text)
            .ToList();

        CollectionAssert.AreEqual(
            new[] { "1e-3", "4", "1.5E+6", "7", "1e3", "12", "0x1e", "3", "1e", "1e3e", "4" },
            numbers);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Cpp_DecimalDigitSeparatorsDoNotSplitSignedExponents()
    {
        CollectionAssert.Contains(Spans("x.cpp", "1'000e-3"), ("1'000e-3", SyntaxKind.Number));
        CollectionAssert.DoesNotContain(Spans("x.cpp", "0x1'e-3"), ("0x1'e-3", SyntaxKind.Number));
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("x.m", "MATLAB")]
    [DataRow("x.M", "MATLAB")]
    [DataRow("x.mm", "C-like")]
    [DataRow("x.swift", "Swift")]
    [DataRow("x.dart", "Dart")]
    [DataRow("x.pas", "Pascal")]
    [DataRow("x.pp", "Pascal")]
    [DataRow("x.lpr", "Pascal")]
    [DataRow("x.dpr", "Delphi")]
    [DataRow("x.dpk", "Delphi")]
    [DataRow("x.R", "R")]
    [DataRow("x.tsql", "T-SQL")]
    [DataRow("x.plsql", "PL/SQL")]
    [DataRow("x.pls", "PL/SQL")]
    [DataRow("x.pkb", "PL/SQL")]
    [DataRow("x.pgsql", "PostgreSQL")]
    [DataRow("x.psql", "PostgreSQL")]
    [DataRow("x.mysql", "MySQL")]
    [DataRow("x.sql", "SQL")]
    public void NewLanguages_HaveTheirOwnExtensions(string file, string expected)
    {
        Assert.AreEqual(expected, SyntaxHighlighter.ForFile(file)!.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    [DataRow("MATLAB", "MATLAB")]
    [DataRow("octave", "MATLAB")]
    [DataRow("swift", "Swift")]
    [DataRow("dart", "Dart")]
    [DataRow("pascal", "Pascal")]
    [DataRow("delphi", "Delphi")]
    [DataRow("object pascal", "Delphi")]
    [DataRow("objc", "C-like")]
    [DataRow("vb", "Visual Basic")]
    [DataRow("r", "R")]
    [DataRow("t-sql", "T-SQL")]
    [DataRow("tsql", "T-SQL")]
    [DataRow("pl/sql", "PL/SQL")]
    [DataRow("postgres", "PostgreSQL")]
    [DataRow("mysql", "MySQL")]
    [DataRow("julia", "Julia")]
    [DataRow("gnuplot", "Gnuplot")]
    [DataRow("ssh", "SSH")]
    [DataRow("email headers", "Email headers")]
    public void NewLanguages_AreFoundByTheirNames(string name, string expected)
    {
        Assert.AreEqual(expected, new SyntaxHighlightingService().FindByName(name)!.Name);
    }

    [Timeout(60_000)]
    [TestMethod]
    public void TSql_TreatsAtSignNamesAsVariablesNotKeywords()
    {
        CollectionAssert.Contains(Spans("x.tsql", "DECLARE @select INT"), ("DECLARE", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(Spans("x.tsql", "DECLARE @select INT"), ("select", SyntaxKind.Keyword));
        CollectionAssert.DoesNotContain(Spans("x.tsql", "SELECT @@ROWCOUNT"), ("ROWCOUNT", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.tsql", "GO"), ("GO", SyntaxKind.Keyword));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void MySql_HashStartsAComment_AndBackslashEscapesAQuote()
    {
        CollectionAssert.Contains(Spans("x.mysql", "SELECT 'it\\'s' # c"), ("'it\\'s'", SyntaxKind.String));
        CollectionAssert.Contains(Spans("x.mysql", "SELECT 1 # c"), ("# c", SyntaxKind.Comment));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void PostgreSql_HasNoBackslashEscape_AndDoubledQuoteStaysInside()
    {
        CollectionAssert.Contains(Spans("x.pgsql", "SELECT 'it''s', 'a\\' FROM t"), ("'it''s'", SyntaxKind.String));
        CollectionAssert.Contains(Spans("x.pgsql", "SELECT 'a\\' FROM t"), ("'a\\'", SyntaxKind.String));
    }

    [Timeout(60_000)]
    [TestMethod]
    public void Pascal_IsCaseInsensitive_AndADoubledQuoteIsOneQuote()
    {
        CollectionAssert.Contains(Spans("x.pas", "BEGIN WriteLn('it''s') END"), ("BEGIN", SyntaxKind.Keyword));
        CollectionAssert.Contains(Spans("x.pas", "WriteLn('it''s')"), ("'it''s'", SyntaxKind.String));
    }
}
