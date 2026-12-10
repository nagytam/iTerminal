namespace iConsole.Helper;

/// <summary>What a stretch of source text is, for colouring.</summary>
public enum SyntaxKind
{
    Plain,
    Keyword,
    String,
    Comment,
    Number,
    /// <summary>A line added by a patch (<c>+text</c>).</summary>
    Added,
    /// <summary>A line removed by a patch (<c>-text</c>).</summary>
    Removed,
}

/// <summary>A coloured stretch of one line: <c>Start</c> and <c>Length</c> in characters.</summary>
public readonly record struct SyntaxSpan(int Start, int Length, SyntaxKind Kind);

/// <summary>
/// The lexical rules of one language, just enough to colour it: keywords, string quotes, a line comment
/// and a block comment, plus the few spellings that differ between languages (the string escape character,
/// C# verbatim strings, hyphenated cmdlet names, <c>$variables</c> and <c>#</c> preprocessor lines). It is a
/// colouring aid, not a parser — an unterminated string ends with its line.
/// </summary>
public sealed class SyntaxLanguage
{
    public SyntaxLanguage(
        string name,
        IEnumerable<string> keywords,
        string[] lineComments,
        (string Start, string End)? blockComment = null,
        string stringQuotes = "\"'",
        bool ignoreCase = false,
        char stringEscape = '\\',
        bool verbatimStrings = false,
        bool hyphenatedWords = false,
        string variableSigils = "",
        bool preprocessorDirectives = false,
        bool doubledQuotes = false,
        bool tripleQuotes = false,
        char keyDelimiter = '\0',
        bool sectionHeaders = false,
        bool unifiedDiff = false)
    {
        Name = name;
        Keywords = new HashSet<string>(keywords, ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        LineComments = lineComments;
        BlockComment = blockComment;
        StringQuotes = stringQuotes;
        StringEscape = stringEscape;
        VerbatimStrings = verbatimStrings;
        HyphenatedWords = hyphenatedWords;
        VariableSigils = variableSigils;
        PreprocessorDirectives = preprocessorDirectives;
        DoubledQuotes = doubledQuotes;
        TripleQuotes = tripleQuotes;
        KeyDelimiter = keyDelimiter;
        SectionHeaders = sectionHeaders;
        UnifiedDiff = unifiedDiff;
    }

    public string Name { get; }
    public HashSet<string> Keywords { get; }
    public string[] LineComments { get; }
    public (string Start, string End)? BlockComment { get; }
    public string StringQuotes { get; }

    /// <summary>The character that escapes the next one inside a string; <c>'\0'</c> for none (PowerShell uses the backtick).</summary>
    public char StringEscape { get; }

    /// <summary>C# <c>@"…"</c> strings: no backslash escapes, and a doubled quote is a quote.</summary>
    public bool VerbatimStrings { get; }

    /// <summary>Whether a word may contain hyphens, so <c>Write-Host</c> and <c>ForEach-Object</c> are one word.</summary>
    public bool HyphenatedWords { get; }

    /// <summary>The sigils that start a variable (<c>$</c> in PowerShell, <c>$@%</c> in Perl); a keyword right after one is a name, not a keyword. Empty for none.</summary>
    public string VariableSigils { get; }

    /// <summary>Whether a <c>#</c> at the start of a line opens a preprocessor directive (<c>#include</c>, <c>#region</c>), coloured as a keyword.</summary>
    public bool PreprocessorDirectives { get; }

    /// <summary>VB <c>"say ""hi"""</c>: a doubled quote inside a string is one quote, and there are no backslash escapes.</summary>
    public bool DoubledQuotes { get; }

    /// <summary>Python triple-quoted strings on one line; a string that runs past the line ends with it.</summary>
    public bool TripleQuotes { get; }

    /// <summary>The character that ends a key on a line of a key-value format (<c>:</c> in YAML, <c>=</c> in INI); the key is coloured as a keyword. <c>'\0'</c> for none.</summary>
    public char KeyDelimiter { get; }

    /// <summary>Whether a line that starts with <c>[</c> is a section header (<c>[core]</c>), coloured as a keyword.</summary>
    public bool SectionHeaders { get; }

    /// <summary>
    /// Whether the text is a unified diff or patch: each line is coloured by its first character (<c>+</c> added, <c>-</c>
    /// removed, <c>@@</c> hunk header, file header lines), and the lines are independent of one another.
    /// </summary>
    public bool UnifiedDiff { get; }
}

/// <summary>
/// Picks a <see cref="SyntaxLanguage"/> from a file name and splits lines into coloured spans. A block comment
/// runs over several lines, so a line is tokenized from the state the line before it ended in
/// (<see cref="Tokenize"/> returns the state the next line starts in).
/// </summary>
public static class SyntaxHighlighter
{
    private static readonly string[] CLikeKeywords =
    [
        "abstract", "as", "async", "await", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
        "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit",
        "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int",
        "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
        "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
        "short", "sizeof", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof", "uint",
        "ulong", "unchecked", "unsafe", "ushort", "using", "var", "virtual", "void", "volatile", "while", "record",
        "init", "required", "yield", "when", "where", "get", "set", "partial", "function", "let", "export", "import",
        "from", "extends", "implements", "package", "final", "throws", "super", "instanceof", "typedef", "union",
        "template", "typename", "auto", "register", "signed", "unsigned", "inline", "nullptr", "fn", "mut", "impl",
        "trait", "pub", "match", "loop", "mod", "use", "crate", "self", "type", "func", "defer", "go", "chan", "range",
        "map", "interface", "select", "val", "fun", "object", "companion", "data", "open", "override", "lateinit",
    ];

    private static readonly string[] PythonKeywords =
    [
        "and", "as", "assert", "async", "await", "break", "class", "continue", "def", "del", "elif", "else", "except",
        "False", "finally", "for", "from", "global", "if", "import", "in", "is", "lambda", "None", "nonlocal", "not",
        "or", "pass", "raise", "return", "True", "try", "while", "with", "yield", "self", "print",
    ];

    private static readonly string[] ShellKeywords =
    [
        "if", "then", "else", "elif", "fi", "for", "while", "until", "do", "done", "case", "esac", "in", "function",
        "return", "exit", "export", "local", "readonly", "echo", "cd", "set", "unset", "source", "alias", "trap",
        "break", "continue", "shift", "declare", "typeset", "eval", "exec", "printf", "read", "test", "getopts", "select",
        "time", "let", "wait", "umask", "pushd", "popd", "hash", "type", "builtin", "command", "coproc",
    ];

    /// <summary>C# keywords and the contextual ones that read as keywords (<c>get</c>, <c>nameof</c>, LINQ's <c>from</c>); not <c>value</c> or <c>by</c>, which are often names.</summary>
    private static readonly string[] CSharpKeywords =
    [
        "abstract", "as", "async", "await", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class",
        "const", "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit",
        "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int",
        "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
        "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
        "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try", "typeof",
        "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "var", "virtual", "void", "volatile", "while",
        "nint", "nuint", "dynamic", "record", "init", "required", "file", "scoped", "global", "nameof", "with", "and",
        "or", "not", "when", "where", "yield", "partial", "get", "set", "from", "select", "orderby", "ascending", "descending",
    ];

    /// <summary>Java keywords, the literals and the contextual <c>var</c>, <c>record</c>, <c>yield</c>, <c>sealed</c> and <c>permits</c>.</summary>
    private static readonly string[] JavaKeywords =
    [
        "abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default",
        "do", "double", "else", "enum", "extends", "final", "finally", "float", "for", "goto", "if", "implements", "import",
        "instanceof", "int", "interface", "long", "native", "new", "package", "private", "protected", "public", "return",
        "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws", "transient", "try",
        "void", "volatile", "while", "true", "false", "null", "var", "record", "yield", "sealed", "permits",
    ];

    /// <summary>C++ keywords, the alternative spellings (<c>and</c>, <c>not_eq</c>) and the contextual <c>final</c>, <c>override</c>, <c>import</c>, <c>module</c>.</summary>
    private static readonly string[] CppKeywords =
    [
        "alignas", "alignof", "and", "and_eq", "asm", "auto", "bitand", "bitor", "bool", "break", "case", "catch", "char",
        "char8_t", "char16_t", "char32_t", "class", "compl", "concept", "const", "consteval", "constexpr", "constinit",
        "const_cast", "continue", "co_await", "co_return", "co_yield", "decltype", "default", "delete", "do", "double",
        "dynamic_cast", "else", "enum", "explicit", "export", "extern", "false", "float", "for", "friend", "goto", "if",
        "inline", "int", "long", "mutable", "namespace", "new", "noexcept", "not", "not_eq", "nullptr", "operator", "or",
        "or_eq", "private", "protected", "public", "register", "reinterpret_cast", "requires", "return", "short", "signed",
        "sizeof", "static", "static_assert", "static_cast", "struct", "switch", "template", "this", "thread_local", "throw",
        "true", "try", "typedef", "typeid", "typename", "union", "unsigned", "using", "virtual", "void", "volatile",
        "wchar_t", "while", "xor", "xor_eq", "override", "final", "import", "module",
    ];

    /// <summary>
    /// PowerShell keywords, the operators written after a hyphen (<c>-eq</c> is read as <c>eq</c>), and the common cmdlets.
    /// PowerShell is case-insensitive, so the list is matched without regard to case.
    /// </summary>
    private static readonly string[] PowerShellKeywords =
    [
        "begin", "break", "catch", "class", "continue", "data", "define", "do", "dynamicparam", "else", "elseif", "end",
        "enum", "exit", "filter", "finally", "for", "foreach", "from", "function", "hidden", "if", "in", "param", "process",
        "return", "static", "switch", "throw", "trap", "try", "until", "using", "var", "while", "workflow", "parallel",
        "sequence", "configuration", "inlinescript", "true", "false", "null",
        "and", "or", "not", "xor", "eq", "ne", "gt", "ge", "lt", "le", "is", "isnot", "as", "notin",
        "Write-Host", "Write-Output", "Write-Error", "Write-Warning", "Write-Verbose", "Read-Host", "Get-ChildItem",
        "Get-Content", "Set-Content", "Add-Content", "Get-Item", "Get-Process", "Get-Service", "Get-Command", "Get-Help",
        "Get-Member", "Get-Location", "Set-Location", "Set-Variable", "Get-Variable", "New-Item", "Remove-Item", "Copy-Item",
        "Move-Item", "Rename-Item", "Test-Path", "Start-Process", "Stop-Process", "Start-Sleep", "Invoke-Expression",
        "Invoke-Command", "Invoke-WebRequest", "Invoke-RestMethod", "Import-Module", "Export-ModuleMember",
        "Select-Object", "Where-Object", "ForEach-Object", "Sort-Object", "Group-Object", "Measure-Object",
        "Format-Table", "Format-List", "Out-File", "Out-Null", "Out-String", "ConvertTo-Json", "ConvertFrom-Json",
        "Set-StrictMode", "Set-ExecutionPolicy", "Get-ExecutionPolicy", "Start-Job", "Receive-Job", "Wait-Job",
    ];

    /// <summary>C keywords (C99 and C11), without the C++-only words.</summary>
    private static readonly string[] CKeywords =
    [
        "auto", "break", "case", "char", "const", "continue", "default", "do", "double", "else", "enum", "extern", "float",
        "for", "goto", "if", "inline", "int", "long", "register", "restrict", "return", "short", "signed", "sizeof", "static",
        "struct", "switch", "typedef", "union", "unsigned", "void", "volatile", "while", "_Alignas", "_Alignof", "_Atomic",
        "_Bool", "_Complex", "_Generic", "_Imaginary", "_Noreturn", "_Static_assert", "_Thread_local",
    ];

    /// <summary>Go keywords, the predeclared constants and the common predeclared types.</summary>
    private static readonly string[] GoKeywords =
    [
        "break", "case", "chan", "const", "continue", "default", "defer", "else", "fallthrough", "for", "func", "go", "goto",
        "if", "import", "interface", "map", "package", "range", "return", "select", "struct", "switch", "type", "var",
        "true", "false", "nil", "iota", "any", "error", "string", "bool", "int", "int64", "uint8", "byte", "rune", "float64",
    ];

    /// <summary>Rust keywords, the reserved words and the primitive types a reader expects to be coloured.</summary>
    private static readonly string[] RustKeywords =
    [
        "as", "async", "await", "break", "const", "continue", "crate", "dyn", "else", "enum", "extern", "false", "fn", "for",
        "if", "impl", "in", "let", "loop", "match", "mod", "move", "mut", "pub", "ref", "return", "self", "Self", "static",
        "struct", "super", "trait", "true", "type", "unsafe", "use", "where", "while", "abstract", "become", "box", "do",
        "final", "macro", "override", "priv", "typeof", "unsized", "virtual", "yield", "try",
        "bool", "char", "str", "i8", "i16", "i32", "i64", "i128", "isize", "u8", "u16", "u32", "u64", "u128", "usize", "f32", "f64",
    ];

    /// <summary>JavaScript keywords, the literals and the contextual <c>let</c>, <c>static</c>, <c>async</c>, <c>await</c>, <c>yield</c>, <c>of</c>.</summary>
    private static readonly string[] JavaScriptKeywords =
    [
        "await", "break", "case", "catch", "class", "const", "continue", "debugger", "default", "delete", "do", "else",
        "export", "extends", "false", "finally", "for", "function", "if", "import", "in", "instanceof", "let", "new", "null",
        "return", "static", "super", "switch", "this", "throw", "true", "try", "typeof", "undefined", "var", "void", "while",
        "with", "yield", "async", "of",
    ];

    private static readonly string[] SqlKeywords =
    [
        "select", "from", "where", "insert", "into", "values", "update", "set", "delete", "create", "table", "alter",
        "drop", "index", "view", "join", "inner", "left", "right", "outer", "on", "group", "by", "order", "having",
        "union", "all", "distinct", "as", "and", "or", "not", "null", "is", "in", "like", "between", "exists", "case",
        "when", "then", "else", "end", "limit", "offset", "primary", "key", "foreign", "references", "default",
        "constraint", "unique", "begin", "commit", "rollback", "transaction", "int", "varchar", "text", "date",
        "integer", "bigint", "smallint", "decimal", "numeric", "float", "double", "char", "boolean", "timestamp", "time",
        "true", "false", "cross", "full", "natural", "using", "intersect", "except", "with", "recursive", "over",
        "partition", "asc", "desc", "count", "sum", "avg", "min", "max", "cast", "coalesce", "any", "some", "if",
        "truncate", "add", "column", "database", "schema", "grant", "revoke", "procedure", "function", "trigger",
        "returns", "return", "declare", "while", "for", "each", "row", "cascade", "check", "auto_increment",
        "identity", "explain", "use", "replace", "merge", "fetch", "next", "only", "rows", "first", "last",
    ];

    /// <summary>
    /// COBOL reserved words: the divisions, the data and procedure clauses, the statements and their phrases. COBOL is
    /// case-insensitive and its names use hyphens (<c>WS-TOTAL</c>, <c>END-IF</c>), so they are matched as whole words.
    /// </summary>
    private static readonly string[] CobolKeywords =
    [
        "identification", "environment", "data", "procedure", "division", "section", "program-id", "author", "date-written",
        "date-compiled", "configuration", "input-output", "file-control", "select", "assign", "organization", "access", "mode",
        "sequential", "indexed", "relative", "record", "key", "file", "fd", "sd", "working-storage", "local-storage", "linkage",
        "file-section", "value", "values", "pic", "picture", "comp", "comp-1", "comp-2", "comp-3", "binary", "display",
        "occurs", "redefines", "filler", "usage", "sign", "leading", "trailing", "separate", "justified", "blank", "zero",
        "zeros", "zeroes", "spaces", "high-values", "low-values", "quote", "quotes", "all", "copy", "replace", "using",
        "returning", "reference", "content", "move", "corresponding", "corr", "add", "subtract", "multiply", "divide",
        "giving", "remainder", "by", "to", "from", "into", "compute", "if", "then", "else", "end-if", "evaluate", "end-evaluate",
        "when", "other", "also", "perform", "end-perform", "until", "varying", "times", "thru", "through", "go", "goto",
        "stop", "run", "exit", "program", "call", "cancel", "goback", "accept", "initialize", "inspect", "tallying",
        "replacing", "string", "unstring", "delimited", "delimiter", "pointer", "open", "close", "input", "output", "i-o",
        "extend", "read", "write", "rewrite", "delete", "start", "at", "end", "end-read", "end-write", "end-start",
        "end-delete", "end-add", "end-subtract", "end-multiply", "end-divide", "end-compute", "end-call", "end-string",
        "end-unstring", "invalid", "not", "next", "return", "end-return", "sort", "merge", "search", "end-search", "set", "release",
        "continue", "rounded", "size", "on", "overflow", "exception", "error", "and", "or", "is", "equal", "greater", "less",
        "than", "numeric", "alphabetic", "class", "condition", "true", "false", "positive", "negative", "first", "last", "lock",
        "unlock", "ascending", "descending", "index", "in", "of", "function", "intrinsic", "upon", "exec", "end-exec",
        "debugging", "use", "report", "initiate", "generate", "terminate", "suppress", "allocate", "free",
    ];

    /// <summary>
    /// Fortran keywords: the program units, declarations, control constructs, I/O statements, the logical constants and the
    /// common intrinsic functions. Fortran is case-insensitive, and <c>endif</c> and <c>end if</c> are both spellings.
    /// </summary>
    private static readonly string[] FortranKeywords =
    [
        "program", "end", "endprogram", "subroutine", "endsubroutine", "function", "endfunction", "module", "endmodule",
        "submodule", "endsubmodule", "contains", "use", "only", "rename", "implicit", "none", "import", "integer", "real",
        "double", "precision", "complex", "logical", "character", "type", "endtype", "class", "dimension", "parameter",
        "allocatable", "pointer", "target", "intent", "in", "out", "inout", "optional", "save", "data", "common",
        "equivalence", "external", "intrinsic", "interface", "endinterface", "procedure", "extends", "abstract", "public",
        "private", "protected", "sequence", "kind", "len", "result", "recursive", "pure", "elemental", "impure",
        "if", "then", "else", "elseif", "endif", "do", "while", "enddo", "concurrent", "select", "case", "endselect", "default",
        "where", "elsewhere", "endwhere", "forall", "endforall", "go", "to", "goto", "continue", "cycle", "exit", "return",
        "stop", "pause", "call", "print", "write", "read", "open", "close", "inquire", "rewind", "backspace", "endfile",
        "format", "allocate", "deallocate", "nullify", "associate", "endassociate", "block", "endblock", "critical",
        "endcritical", "error", "sync", "all", "images", "unit", "file", "status", "iostat", "err", "end", "true", "false",
        "sqrt", "abs", "sin", "cos", "exp", "log", "size", "shape", "sum", "product", "maxval", "minval", "trim", "allocated",
        "present", "merge", "len_trim", "associated",
    ];

    /// <summary>
    /// Modula-2 reserved words. Modula-2 is case-sensitive and its keywords are upper case; the predefined types and
    /// constants are upper case too.
    /// </summary>
    private static readonly string[] ModulaKeywords =
    [
        "AND", "ARRAY", "BEGIN", "BY", "CASE", "CONST", "DEFINITION", "DIV", "DO", "ELSE", "ELSIF", "END", "EXCEPT", "EXIT",
        "EXPORT", "FOR", "FROM", "IF", "IMPLEMENTATION", "IMPORT", "IN", "LOOP", "MOD", "MODULE", "NOT", "OF", "OR",
        "POINTER", "PROCEDURE", "QUALIFIED", "RECORD", "REPEAT", "RETRY", "RETURN", "SET", "THEN", "TO", "TYPE", "UNTIL",
        "VAR", "WHILE", "WITH", "TRUE", "FALSE", "NIL", "INTEGER", "CARDINAL", "REAL", "CHAR", "BOOLEAN", "BITSET", "PROC",
    ];

    /// <summary>
    /// Ada reserved words, and the predefined types and attributes people write most. Ada is case-insensitive.
    /// </summary>
    private static readonly string[] AdaKeywords =
    [
        "abort", "abs", "abstract", "accept", "access", "aliased", "all", "and", "array", "at", "begin", "body", "case",
        "constant", "declare", "delay", "delta", "digits", "do", "else", "elsif", "end", "entry", "exception", "exit", "for",
        "function", "generic", "goto", "if", "in", "interface", "is", "limited", "loop", "mod", "new", "not", "null", "of",
        "or", "others", "out", "overriding", "package", "pragma", "private", "procedure", "protected", "raise", "range",
        "record", "rem", "renames", "requeue", "return", "reverse", "select", "separate", "some", "subtype", "synchronized",
        "tagged", "task", "terminate", "then", "type", "until", "use", "when", "while", "with", "xor", "boolean", "character",
        "float", "integer", "natural", "positive", "string", "duration", "true", "false",
    ];

    /// <summary>
    /// Classic BASIC (GW-BASIC, QBasic and the like): the statements, the flow words, the file and I/O words and the
    /// functions. Matched without regard to case; a name ending in <c>$</c> or <c>%</c> is not a keyword.
    /// </summary>
    private static readonly string[] BasicKeywords =
    [
        "AND", "APPEND", "AS", "BEEP", "CALL", "CASE", "CLEAR", "CLOSE", "CLS", "COLOR", "CONST", "DATA", "DECLARE", "DEF",
        "DEFDBL", "DEFINT", "DEFSNG", "DEFSTR", "DIM", "DO", "DOUBLE", "ELSE", "ELSEIF", "END", "ENVIRON", "EOF", "EQV",
        "ERASE", "ERR", "ERROR", "EXIT", "FIELD", "FOR", "FUNCTION", "GET", "GOSUB", "GOTO", "IF", "IMP", "INPUT", "INTEGER",
        "KILL", "LET", "LINE", "LOCATE", "LONG", "LOOP", "LPRINT", "MOD", "NEXT", "NOT", "ON", "OPEN", "OPTION", "OR", "OUT",
        "PAINT", "POKE", "PRESET", "PRINT", "PSET", "PUT", "RANDOMIZE", "READ", "REDIM", "REM", "RESTORE", "RESUME", "RETURN",
        "RUN", "SCREEN", "SELECT", "SHARED", "SINGLE", "SLEEP", "SOUND", "STATIC", "STEP", "STOP", "STRING", "SUB", "SWAP",
        "SYSTEM", "THEN", "TIMER", "TO", "TROFF", "TRON", "UNTIL", "USING", "VIEW", "WAIT", "WEND", "WHILE", "WIDTH", "WRITE",
        "XOR", "ABS", "ASC", "ATN", "CDBL", "CHR", "CINT", "COS", "CSNG", "CVI", "EXP", "FIX", "HEX", "INKEY", "INP", "INSTR",
        "INT", "LCASE", "LEFT", "LEN", "LOG", "LTRIM", "MID", "MKI", "OCT", "RIGHT", "RND", "RTRIM", "SGN", "SIN", "SPACE",
        "SPC", "SQR", "STR", "TAB", "TAN", "UCASE", "VAL", "VARPTR",
    ];

    /// <summary>
    /// Lisp keywords shared by Common Lisp, Emacs Lisp and Scheme: the definition forms, the binding and control forms,
    /// the condition system and the common list functions. Matched without regard to case, as Common Lisp reads them.
    /// </summary>
    private static readonly string[] LispKeywords =
    [
        "defun", "defmacro", "defvar", "defparameter", "defconstant", "defcustom", "defalias", "defclass", "defmethod",
        "defgeneric", "defstruct", "defpackage", "defsetf", "deftype", "define-condition", "define-syntax", "define",
        "define-record-type", "in-package", "lambda", "let", "let*", "letrec", "let-values", "flet", "labels", "macrolet",
        "symbol-macrolet", "progn", "prog1", "prog2", "begin", "if", "when", "unless", "cond", "else", "case", "ecase",
        "typecase", "etypecase", "and", "or", "not", "nil", "t", "quote", "function", "setq", "setf", "set!", "psetf",
        "incf", "decf", "push", "pop", "loop", "do", "do*", "dolist", "dotimes", "return", "return-from", "block",
        "tagbody", "go", "multiple-value-bind", "values", "handler-case", "handler-bind", "restart-case", "unwind-protect",
        "catch", "throw", "error", "signal", "warn", "funcall", "apply", "declare", "declaim", "the", "eval-when",
        "with-open-file", "with-output-to-string", "with-slots", "make-instance", "slot-value", "ignore", "format", "print",
        "display", "newline", "eq", "eql", "equal", "typep", "cons", "car", "cdr", "list", "append", "mapcar", "mapc",
        "reduce", "remove-if", "member", "assoc", "length", "nth", "vector", "aref", "gensym", "intern", "call/cc",
    ];

    /// <summary>
    /// Prolog: the control and database predicates, the built-in arithmetic and type tests, and the list and text library.
    /// Prolog is case-sensitive; a name that starts with a capital letter or an underscore is a variable and never a keyword.
    /// </summary>
    private static readonly string[] PrologKeywords =
    [
        "is", "mod", "rem", "div", "not", "true", "fail", "false", "call", "once", "ignore", "catch", "throw", "halt",
        "findall", "bagof", "setof", "forall", "aggregate_all", "assert", "asserta", "assertz", "retract", "retractall",
        "abolish", "clause", "dynamic", "discontiguous", "initialization", "module", "use_module", "ensure_loaded", "consult",
        "include", "op", "table", "write", "writeln", "writeq", "print", "write_canonical", "nl", "tab", "format", "read",
        "read_term", "open", "close", "current_op", "current_predicate", "listing", "atom", "atomic", "atom_length",
        "atom_codes", "atom_chars", "atom_string", "atom_number", "atom_concat", "sub_atom", "number_codes", "number_chars",
        "number_string", "string", "string_concat", "string_chars", "string_codes", "string_length", "split_string",
        "sub_string", "char_code", "var", "nonvar", "number", "integer", "float", "compound", "callable", "is_list",
        "ground", "functor", "arg", "copy_term", "length", "append", "member", "memberchk", "reverse", "nth0", "nth1",
        "msort", "sort", "predsort", "between", "succ", "plus", "maplist", "foldl", "exclude", "last",
        "sum_list", "max_list", "min_list", "select", "permutation", "phrase",
    ];

    /// <summary>
    /// Assembly mnemonics and directives for x86 and x86-64 in NASM, MASM and GNU as syntax, the common registers, and the
    /// data and section directives. Assembly is written in either case, so the list is matched without regard to case.
    /// </summary>
    private static readonly string[] AssemblyKeywords =
    [
        "mov", "movzx", "movsx", "movsxd", "movs", "movsb", "movsw", "movsd", "movq", "movabs", "lea", "push", "pop", "pushf", "popf",
        "add", "adc", "sub", "sbb", "inc", "dec", "neg", "mul", "imul", "div", "idiv", "cmp", "test", "and", "or", "xor", "not",
        "shl", "shr", "sal", "sar", "rol", "ror", "shld", "shrd", "bt", "bsf", "bsr", "cmov", "xchg", "cmpxchg", "bswap",
        "jmp", "je", "jne", "jz", "jnz", "jg", "jge", "jl", "jle", "ja", "jae", "jb", "jbe", "js", "jns", "jo", "jno", "jc", "jnc",
        "jcxz", "jecxz", "jrcxz", "loop", "loope", "loopne", "call", "ret", "retn", "retf", "leave", "enter", "int", "into", "iret",
        "syscall", "sysenter", "sysexit", "nop", "hlt", "cli", "sti", "clc", "stc", "cld", "std", "cpuid", "rdtsc", "in", "out",
        "rep", "repe", "repne", "repz", "repnz", "cbw", "cwd", "cdq", "cqo", "cwde", "cdqe", "stosb", "stosw", "stosd", "stosq",
        "lodsb", "lodsw", "lodsd", "lodsq", "scasb", "scasw", "scasd", "scasq", "cmpsb", "cmpsw", "cmpsd", "cmpsq",
        "addss", "addsd", "subss", "subsd", "mulss", "mulsd", "divss", "divsd", "movss", "movsd", "movaps", "movups", "movdqa",
        "movdqu", "pxor", "paddd", "paddq", "vmovdqu", "vmovdqa", "vpxor", "vaddps", "vmulps", "ldr", "str", "b", "bl", "bx",
        "blx", "cbz", "cbnz", "adr", "adrp", "stp", "ldp", "svc", "ret",
        "db", "dw", "dd", "dq", "dt", "resb", "resw", "resd", "resq", "rest", "equ", "times", "section", "segment", "global",
        "globl", "extern", "external", "org", "align", "alignb", "bits", "use16", "use32", "use64", "struc", "endstruc", "macro",
        "endmacro", "proc", "endp", "ends", "assume", "include", "incbin", "label", "ptr", "offset", "byte", "word", "dword",
        "qword", "text", "data", "bss", "rodata", "type", "size", "ascii", "asciz", "string", "quad", "long", "short", "zero",
        "rax", "rbx", "rcx", "rdx", "rsi", "rdi", "rsp", "rbp", "rip", "eax", "ebx", "ecx", "edx", "esi", "edi", "esp", "ebp", "eip",
        "ax", "bx", "cx", "dx", "si", "di", "sp", "bp", "al", "bl", "cl", "dl", "ah", "bh", "ch", "dh", "ah", "sil", "dil",
        "r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15", "r8d", "r9d", "r10d", "r11d", "r12d", "r13d", "r14d", "r15d",
        "xmm0", "xmm1", "xmm2", "xmm3", "xmm4", "xmm5", "xmm6", "xmm7", "ymm0", "ymm1", "ymm2", "ymm3", "st0",
        "x0", "x1", "x2", "x3", "x4", "x5", "x6", "x7", "w0", "w1", "w2", "w3", "sp", "lr", "pc",
    ];

    /// <summary>MATLAB keywords: the control flow, the block words of functions and classes, and the logical constants. MATLAB is case-sensitive.</summary>
    private static readonly string[] MatlabKeywords =
    [
        "break", "case", "catch", "classdef", "continue", "else", "elseif", "end", "enumeration", "events", "for", "function",
        "global", "if", "methods", "otherwise", "parfor", "persistent", "properties", "return", "spmd", "switch", "try",
        "while", "arguments", "true", "false",
    ];

    /// <summary>Swift keywords: the declarations, statements and expressions, the contextual words such as <c>get</c>, <c>weak</c> and <c>override</c>, and the common types.</summary>
    private static readonly string[] SwiftKeywords =
    [
        "associatedtype", "class", "deinit", "enum", "extension", "fileprivate", "func", "import", "init", "inout", "internal",
        "let", "open", "operator", "private", "precedencegroup", "protocol", "public", "rethrows", "static", "struct",
        "subscript", "typealias", "var", "break", "case", "catch", "continue", "default", "defer", "do", "else", "fallthrough",
        "for", "guard", "if", "in", "repeat", "return", "throw", "switch", "where", "while", "Any", "as", "async", "await",
        "false", "is", "nil", "self", "Self", "super", "throws", "true", "try", "convenience", "didSet", "dynamic", "final",
        "get", "indirect", "infix", "lazy", "mutating", "nonmutating", "optional", "override", "postfix", "prefix", "required",
        "set", "some", "unowned", "weak", "willSet", "Int", "UInt", "Double", "Float", "Bool", "String", "Character", "Void",
    ];

    /// <summary>Dart keywords, the built-in identifiers that read as keywords (<c>get</c>, <c>late</c>, <c>mixin</c>), and the common built-in types.</summary>
    private static readonly string[] DartKeywords =
    [
        "abstract", "as", "assert", "async", "await", "break", "case", "catch", "class", "const", "continue", "covariant",
        "default", "deferred", "do", "dynamic", "else", "enum", "export", "extends", "extension", "external", "factory", "false",
        "final", "finally", "for", "Function", "get", "hide", "if", "implements", "import", "in", "interface", "is", "late",
        "library", "mixin", "new", "null", "on", "operator", "part", "required", "rethrow", "return", "set", "show", "static",
        "super", "switch", "sync", "this", "throw", "true", "try", "typedef", "var", "void", "while", "with", "yield",
        "bool", "double", "int", "num", "String",
    ];

    /// <summary>
    /// Standard Pascal and Free Pascal reserved words and the unit structure (<c>unit</c>, <c>uses</c>, <c>interface</c>).
    /// Pascal is case-insensitive, so the list is matched without regard to case.
    /// </summary>
    private static readonly string[] PascalKeywords =
    [
        "and", "array", "asm", "begin", "break", "case", "const", "continue", "div", "do", "downto", "else", "end", "except",
        "file", "finally", "for", "function", "goto", "if", "in", "inherited", "label", "mod", "nil", "not", "object", "of",
        "or", "packed", "procedure", "program", "raise", "record", "repeat", "set", "shl", "shr", "string", "then", "to", "try",
        "type", "until", "var", "while", "with", "xor", "unit", "uses", "interface", "implementation", "initialization",
        "finalization", "true", "false",
    ];

    /// <summary>
    /// Delphi (Object Pascal) keywords: the Pascal words plus the class, property, visibility and exception words, and the
    /// directives that read as keywords (<c>override</c>, <c>virtual</c>, <c>reintroduce</c>). Case-insensitive.
    /// </summary>
    private static readonly string[] DelphiKeywords =
    [
        .. PascalKeywords, "absolute", "abstract", "as", "class", "constructor", "default", "destructor", "dispinterface", "exports",
        "helper", "index", "inline", "is", "library", "operator", "out", "overload", "override", "private", "property",
        "protected", "public", "published", "reintroduce", "resourcestring", "sealed", "stored", "strict", "threadvar", "virtual",
        "on",
    ];

    private static readonly string[] MarkupKeywords = [];

    private static readonly string[] DataKeywords = ["true", "false", "null", "yes", "no", "on", "off"];

    private static readonly SyntaxLanguage CLike = new(
        "C-like", CLikeKeywords, ["//"], ("/*", "*/"), "\"'`");

    private static readonly SyntaxLanguage CSharp = new(
        "C#", CSharpKeywords, ["//"], ("/*", "*/"), "\"'", verbatimStrings: true, preprocessorDirectives: true);

    private static readonly SyntaxLanguage Java = new(
        "Java", JavaKeywords, ["//"], ("/*", "*/"), "\"'");

    private static readonly SyntaxLanguage Cpp = new(
        "C++", CppKeywords, ["//"], ("/*", "*/"), "\"'", preprocessorDirectives: true);

    private static readonly SyntaxLanguage PowerShell = new(
        "PowerShell", PowerShellKeywords, ["#"], ("<#", "#>"), "\"'", ignoreCase: true,
        stringEscape: '`', hyphenatedWords: true, variableSigils: "$");

    private static readonly SyntaxLanguage C = new(
        "C", CKeywords, ["//"], ("/*", "*/"), "\"'", preprocessorDirectives: true);

    private static readonly SyntaxLanguage Go = new(
        "Go", GoKeywords, ["//"], ("/*", "*/"), "\"'`");

    // Rust's single quote is also a lifetime ('a), so only double-quoted strings are coloured.
    private static readonly SyntaxLanguage Rust = new(
        "Rust", RustKeywords, ["//"], ("/*", "*/"), "\"");

    private static readonly SyntaxLanguage JavaScript = new(
        "JavaScript", JavaScriptKeywords, ["//"], ("/*", "*/"), "\"'`");

    private static readonly SyntaxLanguage TypeScript = new(
        "TypeScript",
        [.. JavaScriptKeywords, "abstract", "accessor", "any", "as", "asserts", "bigint", "boolean", "declare", "enum",
         "implements", "infer", "interface", "is", "keyof", "module", "namespace", "never", "number", "object", "out", "override",
         "private", "protected", "public", "readonly", "satisfies", "string", "symbol", "type", "unique", "unknown", "using"],
        ["//"], ("/*", "*/"), "\"'`");

    private static readonly SyntaxLanguage Python = new(
        "Python", PythonKeywords, ["#"], null, "\"'", tripleQuotes: true);

    private static readonly SyntaxLanguage Ruby = new(
        "Ruby",
        ["BEGIN", "END", "alias", "and", "begin", "break", "case", "class", "def", "defined", "do", "else", "elsif",
         "end", "ensure", "false", "for", "if", "in", "module", "next", "nil", "not", "or", "redo", "rescue", "retry",
         "return", "self", "super", "then", "true", "undef", "unless", "until", "when", "while", "yield",
         "__FILE__", "__LINE__", "__ENCODING__"],
        ["#"], null, "\"'", variableSigils: "$@");

    private static readonly SyntaxLanguage Shell = new(
        "Shell", ShellKeywords, ["#"], null, "\"'", hyphenatedWords: true, variableSigils: "$");

    private static readonly SyntaxLanguage Yaml = new(
        "YAML", DataKeywords, ["#"], null, "\"'", ignoreCase: true, doubledQuotes: true, keyDelimiter: ':');

    private static readonly SyntaxLanguage Toml = new(
        "TOML", DataKeywords, ["#"], null, "\"'", ignoreCase: true, keyDelimiter: '=', sectionHeaders: true, tripleQuotes: true);

    private static readonly SyntaxLanguage Ini = new(
        "INI", [], [";", "#"], null, "\"'", keyDelimiter: '=', sectionHeaders: true);

    /// <summary>Log files: the severity words are coloured as keywords, and the quoted text of a message as strings.</summary>
    private static readonly SyntaxLanguage Log = new(
        "Log", ["TRACE", "DEBUG", "INFO", "NOTICE", "WARN", "WARNING", "ERROR", "SEVERE", "CRITICAL", "FATAL", "EXCEPTION"],
        [], null, "\"'", ignoreCase: true);

    /// <summary>
    /// Unified diffs and patches (git, <c>diff -u</c>): a line is coloured by its first characters. Added and removed lines
    /// are coloured whole; <c>---</c>/<c>+++</c> file names, <c>@@</c> hunk headers and the git and mail header lines are
    /// keywords, and <c>\ No newline at end of file</c> is a comment. There are no strings: a patch is text in other languages.
    /// </summary>
    private static readonly string[] DiffHeaderPrefixes =
    [
        "diff ", "index ", "--- ", "+++ ", "@@", "new file mode", "deleted file mode", "old mode", "new mode", "similarity index",
        "dissimilarity index", "rename from", "rename to", "copy from", "copy to", "Binary files ", "GIT binary patch",
        "From ", "From:", "Subject:", "Date:",
    ];

    private static readonly SyntaxLanguage Diff = new("Diff", [], [], null, "", unifiedDiff: true);

    private static readonly SyntaxLanguage DotEnv = new(
        "Dotenv", [], ["#"], null, "\"'", keyDelimiter: '=');

    private static readonly SyntaxLanguage Properties = new(
        "Properties", [], ["#"], null, "\"'", keyDelimiter: '=');

    private static readonly SyntaxLanguage Sql = new(
        "SQL", SqlKeywords, ["--"], ("/*", "*/"), "\"'`", ignoreCase: true, doubledQuotes: true);

    /// <summary>
    /// T-SQL (Microsoft SQL Server): the statements, the batch separator <c>GO</c>, the flow words (<c>BEGIN TRY</c>, <c>WHILE</c>)
    /// and the common data types. Matched without regard to case.
    /// </summary>
    private static readonly string[] TSqlKeywords =
    [
        "add", "all", "alter", "and", "any", "as", "asc", "backup", "begin", "between", "break", "by", "case", "catch", "check",
        "close", "clustered", "coalesce", "collate", "column", "commit", "constraint", "continue", "convert", "create", "cross",
        "cursor", "database", "deallocate", "declare", "default", "delete", "desc", "distinct", "drop", "else", "end", "exec",
        "execute", "exists", "exit", "fetch", "for", "foreign", "from", "full", "function", "go", "goto", "group", "having",
        "identity", "if", "in", "index", "inner", "insert", "intersect", "into", "is", "join", "key", "left", "like", "merge",
        "not", "null", "nullif", "of", "off", "on", "open", "option", "or", "order", "outer", "over", "pivot", "primary", "print",
        "procedure", "raiserror", "references", "return", "revoke", "right", "rollback", "rowcount", "save", "schema", "select",
        "set", "table", "then", "throw", "to", "top", "tran", "transaction", "trigger", "truncate", "try", "union", "unique",
        "unpivot", "update", "use", "values", "view", "waitfor", "when", "where", "while", "with", "within",
        "bigint", "binary", "bit", "char", "date", "datetime", "datetime2", "decimal", "float", "int", "money", "nchar", "ntext",
        "numeric", "nvarchar", "real", "smallint", "text", "tinyint", "uniqueidentifier", "varbinary", "varchar", "xml",
    ];

    /// <summary>
    /// Oracle PL/SQL: the block structure (<c>DECLARE</c>, <c>BEGIN</c>, <c>EXCEPTION</c>), the package and procedure words, the
    /// control statements and the Oracle types. Matched without regard to case.
    /// </summary>
    private static readonly string[] PlSqlKeywords =
    [
        "all", "and", "any", "as", "asc", "autonomous_transaction", "begin", "between", "binary_integer", "blob", "body", "boolean",
        "bulk", "by", "case", "clob", "close", "collect", "commit", "constant", "create", "cursor", "date", "declare", "default",
        "delete", "desc", "distinct", "else", "elsif", "end", "exception", "execute", "exists", "exit", "false", "fetch", "for",
        "forall", "from", "function", "goto", "group", "having", "if", "immediate", "in", "insert", "integer", "into", "is", "join",
        "loop", "merge", "mod", "nocopy", "not", "null", "number", "of", "on", "open", "or", "order", "out", "package", "pipe",
        "pipelined", "pls_integer", "pragma", "procedure", "raise", "record", "ref", "rem", "return", "reverse", "rollback",
        "rowid", "savepoint", "select", "set", "subtype", "table", "then", "timestamp", "to", "trigger", "true", "type", "update",
        "using", "values", "varchar2", "nvarchar2", "varray", "when", "where", "while", "with",
    ];

    /// <summary>
    /// PostgreSQL: the SQL words with the PostgreSQL extensions (<c>RETURNING</c>, <c>ILIKE</c>, <c>ON CONFLICT</c>, <c>LATERAL</c>),
    /// the procedural words of PL/pgSQL and the common types. Matched without regard to case.
    /// </summary>
    private static readonly string[] PostgreSqlKeywords =
    [
        "abort", "all", "alter", "analyze", "and", "any", "array", "as", "asc", "begin", "between", "by", "case", "cast", "check",
        "close", "cluster", "collate", "column", "commit", "concurrently", "conflict", "constraint", "copy", "create", "cross",
        "cursor", "declare", "default", "delete", "desc", "distinct", "do", "drop", "else", "end", "except", "excluded", "exists",
        "explain", "extension", "false", "fetch", "for", "foreign", "from", "full", "function", "grant", "group", "having", "if",
        "ilike", "in", "index", "inner", "insert", "intersect", "into", "is", "join", "language", "lateral", "left", "like", "limit",
        "listen", "materialized", "not", "notify", "nothing", "null", "offset", "on", "only", "or", "order", "outer", "over",
        "partition", "perform", "plpgsql", "primary", "procedure", "raise", "recursive", "references", "returning", "returns",
        "revoke", "right", "rollback", "schema", "select", "sequence", "set", "setof", "similar", "some", "table", "then", "to",
        "transaction", "trigger", "true", "truncate", "union", "unique", "update", "using", "vacuum", "values", "view", "when",
        "where", "window", "with", "bigint", "bigserial", "boolean", "date", "integer", "json", "jsonb", "numeric", "serial",
        "text", "timestamp", "timestamptz", "uuid", "varchar",
    ];

    /// <summary>
    /// MySQL and MariaDB: the statements, the storage and column options (<c>ENGINE</c>, <c>AUTO_INCREMENT</c>, <c>UNSIGNED</c>),
    /// <c>DELIMITER</c> and the stored-routine words. Matched without regard to case.
    /// </summary>
    private static readonly string[] MySqlKeywords =
    [
        "add", "all", "alter", "analyze", "and", "as", "asc", "auto_increment", "begin", "between", "blob", "by", "call", "case",
        "change", "character", "charset", "check", "collate", "column", "commit", "constraint", "create", "cross", "database",
        "date", "datetime", "decimal", "default", "delete", "delimiter", "desc", "describe", "distinct", "double", "drop",
        "duplicate", "else", "elseif", "end", "engine", "enum", "exists", "explain", "false", "float", "for", "foreign", "from",
        "full", "function", "group", "having", "if", "ignore", "in", "index", "inner", "insert", "int", "integer", "interval",
        "into", "is", "join", "json", "key", "left", "like", "limit", "lock", "loop", "not", "null", "on", "or", "order", "outer",
        "primary", "procedure", "references", "rename", "repeat", "replace", "return", "revoke", "right", "rollback", "select",
        "set", "show", "signal", "table", "then", "timestamp", "tinyint", "smallint", "bigint", "to", "transaction", "trigger",
        "true", "truncate", "unique", "unlock", "unsigned", "until", "update", "use", "using", "values", "varchar", "view",
        "when", "where", "while", "with", "zerofill",
    ];

    // T-SQL: a single quote is a string (N'…' is a Unicode string), '' is a quote inside it, and a name after @ is a variable,
    // so @count and @@ROWCOUNT are not keywords. [Bracketed] names are not coloured as strings.
    private static readonly SyntaxLanguage TSql = new(
        "T-SQL", TSqlKeywords, ["--"], ("/*", "*/"), "'", ignoreCase: true, stringEscape: '\0', doubledQuotes: true,
        variableSigils: "@");

    // PL/SQL: '--' and '/* */' comments, and '' inside a string. A ':' bind variable is an ordinary name.
    private static readonly SyntaxLanguage PlSql = new(
        "PL/SQL", PlSqlKeywords, ["--"], ("/*", "*/"), "'", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    // PostgreSQL: standard strings have no backslash escapes (E'…' is not told apart), and a double-quoted name is coloured as
    // a string. Dollar-quoted $$ bodies are not recognised, so the code inside them is coloured as plain SQL.
    private static readonly SyntaxLanguage PostgreSql = new(
        "PostgreSQL", PostgreSqlKeywords, ["--"], ("/*", "*/"), "'\"", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    // MySQL: '#' and '--' start comments, strings take backslash escapes, and a backtick names a column or table.
    private static readonly SyntaxLanguage MySql = new(
        "MySQL", MySqlKeywords, ["--", "#"], ("/*", "*/"), "'\"`", ignoreCase: true, doubledQuotes: true);

    private static readonly SyntaxLanguage Markup = new(
        "Markup", MarkupKeywords, [], ("<!--", "-->"), "\"'");

    private static readonly SyntaxLanguage Json = new(
        "JSON", DataKeywords, [], null, "\"");

    private static readonly SyntaxLanguage Config = new(
        "Config", DataKeywords, ["#", ";"], null, "\"'", ignoreCase: true);

    private static readonly SyntaxLanguage Batch = new(
        "Batch",
        ["if", "else", "for", "in", "do", "goto", "call", "echo", "set", "exit", "rem", "setlocal", "endlocal", "not", "exist",
         "defined", "errorlevel", "equ", "neq", "lss", "leq", "gtr", "geq", "cmdextversion", "enabledelayedexpansion",
         "disabledelayedexpansion", "enableextensions", "disableextensions", "pause", "shift", "title", "cls", "cd", "chdir",
         "md", "mkdir", "rd", "rmdir", "del", "erase", "copy", "xcopy", "robocopy", "move", "ren", "rename", "type", "start",
         "pushd", "popd", "choice", "findstr", "find", "where", "timeout", "assoc", "ftype", "path", "prompt", "ver", "vol", "color", "mklink"],
        ["rem ", "::"], null, "\"", ignoreCase: true);

    private static readonly SyntaxLanguage Lua = new(
        "Lua",
        ["and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in", "local", "nil", "not", "or",
         "repeat", "return", "then", "true", "until", "while"],
        ["--"], ("--[[", "]]"), "\"'");

    private static readonly SyntaxLanguage R = new(
        "R",
        ["if", "else", "repeat", "while", "function", "for", "in", "next", "break", "return", "TRUE", "FALSE", "NULL", "NA",
         "NA_integer_", "NA_real_", "NA_character_", "Inf", "NaN", "library", "require", "source", "invisible", "switch",
         "missing", "stop", "warning", "tryCatch", "on.exit", "stopifnot"],
        ["#"], null, "\"'");

    private static readonly SyntaxLanguage Perl = new(
        "Perl",
        ["abs", "and", "bless", "chomp", "close", "cmp", "defined", "delete", "die", "do", "each", "else", "elsif", "eq",
         "eval", "exists", "exit", "for", "foreach", "ge", "grep", "gt", "if", "index", "join", "keys", "last", "le", "length",
         "local", "lc", "uc", "map", "my", "ne", "next", "no", "not", "open", "or", "our", "package", "pop", "print", "printf",
         "push", "redo", "ref", "require", "return", "reverse", "scalar", "shift", "sort", "splice", "split", "sprintf", "state",
         "sub", "substr", "undef", "unless", "until", "unshift", "use", "values", "wantarray", "warn", "while", "xor", "qw", "qq",
         "BEGIN", "END", "__END__", "__DATA__", "__PACKAGE__"],
        ["#"], null, "\"'", variableSigils: "$@%");

    private static readonly SyntaxLanguage Php = new(
        "PHP",
        ["abstract", "and", "array", "as", "break", "callable", "case", "catch", "class", "clone", "const", "continue",
         "declare", "default", "die", "do", "echo", "else", "elseif", "empty", "enddeclare", "endfor", "endforeach", "endif",
         "endswitch", "endwhile", "enum", "eval", "exit", "extends", "final", "finally", "fn", "for", "foreach", "function",
         "global", "goto", "if", "implements", "include", "include_once", "instanceof", "insteadof", "interface", "isset",
         "list", "match", "namespace", "new", "or", "print", "private", "protected", "public", "readonly", "require",
         "require_once", "return", "static", "switch", "throw", "trait", "try", "unset", "use", "var", "while", "xor", "yield",
         "true", "false", "null", "self", "parent"],
        ["//", "#"], ("/*", "*/"), "\"'", ignoreCase: true, variableSigils: "$");

    // COBOL is case-insensitive, its names are hyphenated, and a doubled quote is the only way to put a quote in a literal.
    // The fixed-format comment (an asterisk in column 7) is not recognised: columns are not tracked.
    private static readonly SyntaxLanguage Cobol = new(
        "COBOL", CobolKeywords, ["*>"], null, "\"'", ignoreCase: true, stringEscape: '\0', hyphenatedWords: true, doubledQuotes: true);

    // Fortran is case-insensitive; '!' starts a comment in free form, and a doubled quote is the only quote escape.
    // Assembly: ';' starts a comment in NASM and MASM, '#' in GNU as on x86, and '//' or '@' in GNU as on ARM.
    // Strings take backslash escapes (GNU as and NASM), and a '$' or '%' sigil is ignored, so registers are plain words.
    private static readonly SyntaxLanguage Assembly = new(
        "Assembly", AssemblyKeywords, [";", "#", "//"], ("/*", "*/"), "\"'", ignoreCase: true);

    private static readonly SyntaxLanguage Fortran = new(
        "FORTRAN", FortranKeywords, ["!"], null, "\"'", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    // Modula-2 is case-sensitive, with upper-case keywords. Its comment is '(* *)', which nests in the language but is
    // not nested here: the first '*)' closes it. Strings are single- or double-quoted with no backslash escapes.
    private static readonly SyntaxLanguage Modula = new(
        "Modula-2", ModulaKeywords, [], ("(*", "*)"), "\"'", stringEscape: '\0');

    // Ada is case-insensitive. '--' starts a comment. A doubled quote is a quote inside a string; the single quote is also
    // the attribute mark (Integer'Last) and the character literal ('a'), so only double-quoted strings are coloured.
    private static readonly SyntaxLanguage Ada = new(
        "Ada", AdaKeywords, ["--"], null, "\"", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    /// <summary>
    /// Lean 4 (the theorem prover and programming language): the declaration, term and tactic keywords. Tactic names are
    /// coloured as keywords, as the proof is written with them. The Mathlib-only names are left out on purpose.
    /// </summary>
    private static readonly string[] LeanKeywords =
    [
        "abbrev", "axiom", "by", "calc", "class", "constant", "constructor", "deriving", "do", "else", "end", "example", "exists",
        "extends", "fun", "have", "if", "import", "in", "inductive", "instance", "let", "match", "mutual", "namespace",
        "noncomputable", "open", "opaque", "private", "protected", "partial", "section", "set_option", "show", "structure",
        "then", "theorem", "unsafe", "universe", "variable", "where", "with", "from", "at", "using", "sorry", "Prop", "Type",
        "Sort", "true", "false", "def", "intro", "intros", "exact", "apply", "rfl", "simp", "simp_all", "omega", "decide",
        "induction", "cases", "rcases", "obtain", "rw", "unfold", "refine", "specialize", "contradiction", "assumption",
        "trivial", "linarith", "nlinarith", "norm_num", "ring", "use", "funext", "congr", "left", "right",
        "exfalso", "by_contra", "push_neg", "rintro", "ext", "dsimp", "change", "repeat", "first", "all_goals", "next",
    ];

    // Lean 4 is case-sensitive. '--' starts a line comment and '/- -/' a block comment (a doc comment '/-- -/' opens the same
    // way). Strings are double-quoted with backslash escapes. Lean's Unicode operators (→, ∀, ℕ) are left plain.
    private static readonly SyntaxLanguage Lean = new(
        "Lean", LeanKeywords, ["--"], ("/-", "-/"), "\"", stringEscape: '\\');

    /// <summary>
    /// LaTeX: the document and command names. A command is written with a backslash, which the colouring skips, so
    /// <c>\begin{document}</c> colours <c>begin</c>. Only names that are not common English words are listed, so prose
    /// stays plain.
    /// </summary>
    private static readonly string[] LatexKeywords =
    [
        "documentclass", "usepackage", "begin", "end", "section", "subsection", "subsubsection", "chapter", "paragraph",
        "label", "ref", "eqref", "cite", "citep", "citet", "textbf", "textit", "emph", "frac", "sqrt", "mathbb", "mathcal",
        "mathrm", "left", "right", "sum", "prod", "int", "lim", "newcommand", "renewcommand", "providecommand", "def",
        "maketitle", "tableofcontents", "includegraphics", "bibliography", "bibliographystyle", "input", "include",
        "newpage", "footnote", "hspace", "vspace", "item", "caption", "centering", "noindent", "newtheorem", "proof",
    ];

    // LaTeX: '%' starts a comment to the end of the line. Strings are not a LaTeX concept, so none are coloured.
    private static readonly SyntaxLanguage Latex = new(
        "LaTeX", LatexKeywords, ["%"], null, "", stringEscape: '\0');

    /// <summary>BibTeX: the entry types and the field names of a bibliography (<c>@article{key, author = {...}}</c>).</summary>
    private static readonly string[] BibTexKeywords =
    [
        "article", "book", "booklet", "conference", "inbook", "incollection", "inproceedings", "manual", "mastersthesis",
        "misc", "phdthesis", "proceedings", "techreport", "unpublished", "string", "preamble", "comment",
        "author", "editor", "title", "booktitle", "journal", "volume", "number", "series", "pages", "publisher", "year",
        "month", "address", "edition", "organization", "institution", "school", "howpublished", "note", "doi", "url",
        "isbn", "issn", "abstract", "keywords", "annote", "crossref",
    ];

    // BibTeX: '%' starts a comment outside an entry. Values are in braces or double quotes; the braces nest, so no
    // block-comment pair is set.
    private static readonly SyntaxLanguage BibTex = new(
        "BibTeX", BibTexKeywords, ["%"], null, "\"", ignoreCase: true, stringEscape: '\0');

    /// <summary>
    /// Wolfram Language (Mathematica): the built-in functions most notebooks and packages use. Names are case-sensitive
    /// and start with a capital letter. A notebook (.nb) is written in the same language, so its cell and box heads are
    /// listed too.
    /// </summary>
    private static readonly string[] MathematicaKeywords =
    [
        "Module", "Block", "With", "Function", "Table", "Do", "For", "While", "If", "Which", "Switch", "Return", "Break",
        "Map", "Apply", "Select", "Scan", "Sum", "Product", "Range", "Length", "List", "Association", "Set", "SetDelayed",
        "Clear", "Plot", "ListPlot", "Integrate", "NIntegrate", "D", "Solve", "NSolve", "DSolve", "Limit", "Series",
        "Simplify", "Expand", "Factor", "Sin", "Cos", "Tan", "Exp", "Log", "Sqrt", "Power", "Times", "Plus", "Print",
        "Export", "Import", "Put", "Get", "Needs", "BeginPackage", "EndPackage", "Begin", "End", "Options", "Head",
        "Part", "First", "Last", "Rest", "Append", "Join", "Flatten", "Dimensions", "Pi", "E", "I", "Infinity", "True",
        "False", "Null", "Notebook", "Cell", "BoxData", "StyleBox", "TextData", "CellGroupData", "Graphics", "Image",
    ];

    // Wolfram Language: '(* *)' comments, which nest, and double-quoted strings with backslash escapes.
    private static readonly SyntaxLanguage Mathematica = new(
        "Mathematica", MathematicaKeywords, [], ("(*", "*)"), "\"", stringEscape: '\\');

    /// <summary>Matrix Market (<c>.mtx</c>): the banner words and the sizes of a sparse or dense matrix file.</summary>
    private static readonly string[] MatrixMarketKeywords =
    [
        "matrix", "coordinate", "array", "real", "integer", "complex", "pattern", "symmetric", "general", "skew-symmetric",
        "hermitian",
    ];

    // Matrix Market: '%' starts a comment line, and the banner '%%MatrixMarket' is one of them. Values are numbers.
    private static readonly SyntaxLanguage MatrixMarket = new(
        "Matrix Market", MatrixMarketKeywords, ["%"], null, "", stringEscape: '\0', hyphenatedWords: true);

    /// <summary>
    /// Julia: the keywords of the language and the type and module words most code uses. Macros (<c>@time</c>) and
    /// operators are left plain.
    /// </summary>
    private static readonly string[] JuliaKeywords =
    [
        "abstract", "as", "baremodule", "begin", "break", "catch", "const", "continue", "do", "else", "elseif", "end",
        "export", "false", "finally", "for", "function", "global", "if", "import", "in", "isa", "let", "local", "macro",
        "module", "mutable", "nothing", "missing", "primitive", "public", "quote", "return", "struct", "true", "try", "type",
        "using", "where", "while", "Int", "Int64", "Int32", "Float64", "Float32", "String", "Char", "Bool", "Vector",
        "Matrix", "Array", "Dict", "Tuple", "Any", "Nothing", "Union", "Symbol", "Val", "NaN", "Inf", "pi",
    ];

    // Julia: '#' starts a line comment, '#= =#' a block comment (which nests in the language), and strings are double-quoted
    // with backslash escapes, or triple-quoted across lines. Single quotes are character literals, not strings, and are
    // left out so that a transpose (A') is not read as a string.
    private static readonly SyntaxLanguage Julia = new(
        "Julia", JuliaKeywords, ["#"], ("#=", "=#"), "\"", stringEscape: '\\', tripleQuotes: true);

    /// <summary>
    /// The GNUPLOT commands and the options of <c>plot</c> and <c>set</c>. Case-sensitive, as gnuplot is; the words are
    /// the lower-case spellings.
    /// </summary>
    private static readonly string[] GnuplotKeywords =
    [
        "plot", "splot", "replot", "set", "unset", "show", "reset", "fit", "load", "save", "call", "cd", "pwd", "print",
        "pause", "test", "undefined", "if", "else", "do", "while", "eval", "exit", "quit", "help", "clear", "with", "using",
        "title", "notitle", "lt", "lw", "lc", "pt", "ps", "dt", "linecolor", "linewidth", "linetype", "pointtype",
        "pointsize", "lines", "points", "linespoints", "dots", "impulses", "boxes", "histograms", "histogram", "errorbars",
        "filledcurves", "image", "matrix", "xlabel", "ylabel", "zlabel", "cblabel", "xrange", "yrange", "zrange", "cbrange",
        "xtics", "ytics", "ztics", "key", "grid", "border", "terminal", "output", "samples", "isosamples", "dgrid3d",
        "palette", "multiplot", "format", "datafile", "separator", "missing", "every", "index", "axes", "logscale",
        "label", "arrow", "object", "rotate", "size", "origin", "encoding", "font", "parametric", "polar", "view", "surface",
        "contour", "hidden3d", "pm3d", "colorbox", "fontscale", "dummy", "bind", "fill", "solid", "transparent",
    ];

    // Gnuplot: '#' starts a line comment, and a string is single- or double-quoted with backslash escapes. A line may end
    // with a backslash to continue the command, which is left plain.
    private static readonly SyntaxLanguage Gnuplot = new(
        "Gnuplot", GnuplotKeywords, ["#"], null, "\"'", stringEscape: '\\');

    /// <summary>
    /// OpenSSH client and server configuration, and the key files that have the same line form (<c>authorized_keys</c>,
    /// <c>known_hosts</c>): the directive names and the key-type names. Directive names are case-insensitive, as OpenSSH
    /// reads them.
    /// </summary>
    private static readonly string[] SshKeywords =
    [
        "Host", "Match", "HostName", "User", "Port", "IdentityFile", "IdentitiesOnly", "IdentityAgent", "CertificateFile",
        "ProxyJump", "ProxyCommand", "ForwardAgent", "ForwardX11", "ForwardX11Trusted", "LocalForward", "RemoteForward",
        "DynamicForward", "Include", "AddKeysToAgent", "ServerAliveInterval", "ServerAliveCountMax", "TCPKeepAlive",
        "StrictHostKeyChecking", "UserKnownHostsFile", "GlobalKnownHostsFile", "HashKnownHosts", "Compression", "Ciphers",
        "MACs", "KexAlgorithms", "HostKeyAlgorithms", "PubkeyAcceptedAlgorithms", "PubkeyAuthentication",
        "PasswordAuthentication", "KbdInteractiveAuthentication", "ChallengeResponseAuthentication", "BatchMode",
        "ConnectTimeout", "ControlMaster", "ControlPath", "ControlPersist", "LogLevel", "SendEnv", "SetEnv", "RequestTTY",
        "PermitRootLogin", "AllowUsers", "AllowGroups", "DenyUsers", "DenyGroups", "Subsystem", "ListenAddress",
        "AuthorizedKeysFile", "HostKey", "PermitEmptyPasswords", "MaxAuthTries", "UsePAM", "X11Forwarding", "Banner",
        "ssh-ed25519", "ssh-rsa", "ssh-dss", "ecdsa-sha2-nistp256", "ecdsa-sha2-nistp384", "ecdsa-sha2-nistp521",
        "sk-ssh-ed25519@openssh.com", "sk-ecdsa-sha2-nistp256@openssh.com", "rsa-sha2-256", "rsa-sha2-512",
    ];

    // OpenSSH configuration: '#' starts a comment line. Values may be double-quoted, and words such as 'ssh-ed25519' and
    // hyphenated option names are whole words.
    private static readonly SyntaxLanguage SshConfig = new(
        "SSH", SshKeywords, ["#"], null, "\"", ignoreCase: true, stringEscape: '\0', hyphenatedWords: true);

    /// <summary>
    /// Mail header fields (RFC 5322 and the usual extensions). The field name before the colon is coloured as a key, and
    /// the names are matched case-insensitively, as mail headers are.
    /// </summary>
    private static readonly string[] EmailHeaderKeywords =
    [
        "From", "To", "Cc", "Bcc", "Subject", "Date", "Message-ID", "In-Reply-To", "References", "Reply-To", "Sender",
        "Return-Path", "Received", "Received-SPF", "Authentication-Results", "DKIM-Signature", "ARC-Seal",
        "ARC-Message-Signature", "ARC-Authentication-Results", "MIME-Version", "Content-Type", "Content-Transfer-Encoding",
        "Content-Disposition", "X-Mailer", "X-Originating-IP", "X-Spam-Status", "X-Spam-Score", "List-Unsubscribe",
        "List-Id", "Precedence", "Delivered-To", "Thread-Index", "Importance", "Priority", "User-Agent",
    ];

    // Mail headers: a field is 'Name: value', and a value can continue on the next line when that line starts with a space
    // or a tab. Quoted strings are shown as strings; there are no comments.
    private static readonly SyntaxLanguage EmailHeaders = new(
        "Email headers", EmailHeaderKeywords, [], null, "\"", ignoreCase: true, stringEscape: '\\', hyphenatedWords: true,
        keyDelimiter: ':');

    // Classic BASIC: "REM" (at the start of a statement) and "'" start comments; strings are double-quoted with no escapes,
    // and a line number at the start of a line is a number span. Case-insensitive.
    private static readonly SyntaxLanguage Basic = new(
        "BASIC", BasicKeywords, ["'", "rem "], null, "\"", ignoreCase: true, stringEscape: '\0');

    // Lisp: ';' starts a line comment and '#| |#' a block comment (Common Lisp). Hyphenated names such as make-instance
    // are one word, and the reader ignores case. Only double-quoted strings take backslash escapes;
    // a quote before a form ('x) is not a string. A character literal of a comment or quote character (#\; or #\")
    // is not recognised and starts a comment or a string.
    private static readonly SyntaxLanguage Lisp = new(
        "LISP", LispKeywords, [";"], ("#|", "|#"), "\"", ignoreCase: true, hyphenatedWords: true);

    // Prolog: '%' starts a line comment and '/* */' a block comment. Single-quoted atoms and double-quoted strings are both
    // coloured as strings, and a doubled quote is one quote inside them. Variables are not coloured, so a capital-letter
    // name is never mistaken for a keyword.
    private static readonly SyntaxLanguage Prolog = new(
        "Prolog", PrologKeywords, ["%"], ("/*", "*/"), "\"'", doubledQuotes: true);

    // Visual Basic (VB.NET): case-insensitive, a quote starts a comment, and "" is a quote inside a literal.
    private static readonly SyntaxLanguage VisualBasic = new(
        "Visual Basic",
        ["AddHandler", "As", "Boolean", "ByRef", "ByVal", "Case", "Catch", "Class", "Const", "Dim", "Do", "Double", "Each", "Else",
         "ElseIf", "End", "Enum", "Exit", "False", "Finally", "For", "Function", "If", "Imports", "In", "Integer", "Interface",
         "Is", "Loop", "Me", "Module", "Namespace", "New", "Next", "Nothing", "Not", "Of", "Option", "Or", "OrElse", "And",
         "AndAlso", "Private", "Property", "Protected", "Public", "Return", "Select", "Shared", "Step", "String", "Structure",
         "Sub", "Then", "Throw", "To", "True", "Try", "Using", "Wend", "While", "With", "Friend", "Optional", "ParamArray",
         "Overloads", "Overrides", "Overridable", "MustOverride", "MustInherit", "NotInheritable", "NotOverridable",
         "Inherits", "Implements", "Handles", "WithEvents", "MyBase", "MyClass", "Declare", "Lib", "Static", "Call", "Let",
         "Get", "Set", "ReDim", "Preserve", "Event", "RaiseEvent", "Delegate", "Operator", "Mod", "Like", "GetType", "TypeOf",
         "Async", "Await", "Iterator", "Yield", "Continue", "Goto", "On", "Error", "Resume", "SyncLock", "Byte", "Short", "Long",
         "Single", "Decimal", "Object", "Date", "Char", "Variant", "Global", "Partial"],
        ["'", "rem "], null, "\"", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    // F# is case-sensitive; "//" starts a line comment and "(* *)" a block comment. Only double-quoted strings are coloured,
    // because a single quote is also the start of a character literal ('a').
    private static readonly SyntaxLanguage FSharp = new(
        "F#",
        ["abstract", "and", "as", "assert", "async", "base", "begin", "class", "const", "default", "delegate", "do", "done",
         "downcast", "downto", "elif", "else", "end", "exception", "extern", "false", "finally", "for", "fun", "function",
         "global", "if", "in", "inherit", "inline", "interface", "internal", "lazy", "let", "match", "member", "module",
         "mutable", "namespace", "new", "not", "null", "of", "open", "or", "override", "private", "public", "rec", "return",
         "static", "struct", "then", "to", "true", "try", "type", "upcast", "use", "val", "void", "when", "while", "with", "yield",
         "task"],
        ["//"], ("(*", "*)"), "\"");

    // MATLAB is case-sensitive; '%' starts a comment and '%{ %}' a block. Strings take "" or '' for a quote and no backslash
    // escapes. A single quote after a name is the transpose operator, not a string, but this colouring cannot tell them
    // apart: the rest of that line is coloured as a string.
    private static readonly SyntaxLanguage Matlab = new(
        "MATLAB", MatlabKeywords, ["%"], ("%{", "%}"), "\"'", stringEscape: '\0', doubledQuotes: true);

    // Swift: strings take backslash escapes and \( ) interpolation, "//" and "/* */" comments, and a line can start a """ string.
    // A '#' at the start of a line is a compiler directive (#if, #available).
    private static readonly SyntaxLanguage Swift = new(
        "Swift", SwiftKeywords, ["//"], ("/*", "*/"), "\"", tripleQuotes: true, preprocessorDirectives: true);

    // Dart: single and double quoted strings with backslash escapes, ''' and """ strings, and "//" or "/* */" comments.
    private static readonly SyntaxLanguage Dart = new(
        "Dart", DartKeywords, ["//"], ("/*", "*/"), "\"'", tripleQuotes: true);

    // Pascal and Delphi are case-insensitive. A '{ }' comment is the one block form recognised ('(* *)' is not), '//' is a
    // line comment, and a quote is doubled inside a literal; there are no backslash escapes.
    private static readonly SyntaxLanguage Pascal = new(
        "Pascal", PascalKeywords, ["//"], ("{", "}"), "'", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    private static readonly SyntaxLanguage Delphi = new(
        "Delphi", DelphiKeywords, ["//"], ("{", "}"), "'", ignoreCase: true, stringEscape: '\0', doubledQuotes: true);

    private static readonly SyntaxLanguage BuildFile = new(
        "Build file",
        ["include", "ifeq", "ifneq", "ifdef", "ifndef", "else", "endif", "define", "endef", "export", "override", "vpath",
         "FROM", "RUN", "CMD", "LABEL", "EXPOSE", "ENV", "ADD", "COPY", "ENTRYPOINT", "VOLUME", "USER", "WORKDIR", "ARG",
         "ONBUILD", "STOPSIGNAL", "HEALTHCHECK", "SHELL", "AS"],
        ["#"], null, "\"'");

    /// <summary>Files that have a language by name, because they have no extension, or one that says nothing.</summary>
    private static readonly Dictionary<string, SyntaxLanguage> ByFileName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Dockerfile"] = BuildFile, ["Containerfile"] = BuildFile, ["Makefile"] = BuildFile, ["GNUmakefile"] = BuildFile,
        ["Gemfile"] = Ruby, ["Rakefile"] = Ruby,
        [".bashrc"] = Shell, [".zshrc"] = Shell, [".profile"] = Shell, [".bash_profile"] = Shell,
        [".gitignore"] = Config, [".gitattributes"] = Config, [".dockerignore"] = Config, [".gitconfig"] = Ini, [".npmrc"] = Ini,
        ["Directory.Build.props"] = Markup, ["Directory.Build.targets"] = Markup,
        ["ssh_config"] = SshConfig, ["sshd_config"] = SshConfig, ["authorized_keys"] = SshConfig, ["known_hosts"] = SshConfig,
    };

    private static readonly Dictionary<string, SyntaxLanguage> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".lua"] = Lua, [".vb"] = VisualBasic, [".fs"] = FSharp, [".fsx"] = FSharp, [".fsi"] = FSharp,
        [".mk"] = BuildFile, [".dockerfile"] = BuildFile,
        [".gradle"] = CLike, [".groovy"] = CLike, [".kts"] = CLike, [".proto"] = CLike, [".m"] = Matlab, [".mm"] = CLike,
        [".cs"] = CSharp, [".csx"] = CSharp,
        [".c"] = C, [".h"] = Cpp, [".cpp"] = Cpp, [".cc"] = Cpp, [".cxx"] = Cpp, [".hpp"] = Cpp, [".hh"] = Cpp, [".hxx"] = Cpp,
        [".ps1"] = PowerShell, [".psm1"] = PowerShell, [".psd1"] = PowerShell,
        [".vue"] = Markup, [".svelte"] = Markup, [".xhtml"] = Markup, [".resx"] = Markup, [".nuspec"] = Markup,
        [".tf"] = Config, [".tfvars"] = Config, [".gitignore"] = Config,
        [".java"] = Java, [".js"] = JavaScript, [".jsx"] = JavaScript, [".mjs"] = JavaScript,
        [".ts"] = TypeScript, [".tsx"] = TypeScript, [".go"] = Go, [".rs"] = Rust, [".kt"] = CLike, [".swift"] = Swift, [".php"] = Php,
        [".cob"] = Cobol, [".cbl"] = Cobol, [".cobol"] = Cobol, [".cpy"] = Cobol,
        [".lisp"] = Lisp, [".lsp"] = Lisp, [".cl"] = Lisp, [".asd"] = Lisp, [".el"] = Lisp, [".scm"] = Lisp,
        [".pro"] = Prolog, [".prolog"] = Prolog, [".bas"] = Basic, [".bi"] = Basic, [".lean"] = Lean,
        [".tex"] = Latex, [".sty"] = Latex, [".cls"] = Latex, [".bib"] = BibTex, [".ipynb"] = Json,
        [".wl"] = Mathematica, [".wls"] = Mathematica, [".nb"] = Mathematica, [".mtx"] = MatrixMarket,
        [".jl"] = Julia, [".gp"] = Gnuplot, [".gnu"] = Gnuplot, [".gnuplot"] = Gnuplot, [".plt"] = Gnuplot,
        [".sshconfig"] = SshConfig, [".pub"] = SshConfig, [".headers"] = EmailHeaders, [".mailheader"] = EmailHeaders,
        [".m2"] = Modula, [".def"] = Modula, [".mi"] = Modula, [".adb"] = Ada, [".ads"] = Ada, [".ada"] = Ada,
        [".asm"] = Assembly, [".s"] = Assembly, [".nasm"] = Assembly,
        [".pas"] = Pascal, [".pp"] = Pascal, [".lpr"] = Pascal, [".dpr"] = Delphi, [".dpk"] = Delphi,
        [".f"] = Fortran, [".for"] = Fortran, [".f77"] = Fortran, [".f90"] = Fortran, [".f95"] = Fortran, [".f03"] = Fortran, [".f08"] = Fortran, [".ftn"] = Fortran,
        [".scala"] = CLike, [".dart"] = Dart, [".css"] = CLike, [".scss"] = CLike,
        [".py"] = Python, [".pyw"] = Python, [".rb"] = Ruby, [".pl"] = Perl, [".pm"] = Perl, [".r"] = R,
        [".sh"] = Shell, [".bash"] = Shell, [".zsh"] = Shell,
        [".sql"] = Sql, [".ddl"] = Sql, [".tsql"] = TSql, [".plsql"] = PlSql, [".pls"] = PlSql, [".pkb"] = PlSql, [".pks"] = PlSql,
        [".psql"] = PostgreSql, [".pgsql"] = PostgreSql, [".mysql"] = MySql,
        [".xml"] = Markup, [".html"] = Markup, [".htm"] = Markup, [".xaml"] = Markup, [".csproj"] = Markup,
        [".props"] = Markup, [".targets"] = Markup, [".svg"] = Markup, [".slnx"] = Markup, [".wxs"] = Markup,
        [".json"] = Json, [".jsonc"] = Json,
        [".patch"] = Diff, [".diff"] = Diff,
        [".log"] = Log, [".ini"] = Ini, [".conf"] = Ini, [".cfg"] = Ini, [".editorconfig"] = Ini, [".toml"] = Toml, [".yml"] = Yaml,
        [".yaml"] = Yaml, [".env"] = DotEnv, [".properties"] = Properties,
        [".bat"] = Batch, [".cmd"] = Batch,
    };

    /// <summary>Every language built in, for <see cref="iConsole.Services.ISyntaxHighlightingService"/> to list and look up by name.</summary>
    internal static IReadOnlyList<SyntaxLanguage> BuiltInLanguages { get; } =
        [CLike, CSharp, Java, C, Cpp, Go, Rust, JavaScript, TypeScript, PowerShell, Python, Ruby, Shell, Yaml, Toml, Ini, DotEnv, Properties, Sql, Markup, Json, Config, Batch, Lua, R, Perl, Php, VisualBasic, FSharp, BuildFile, Log, Cobol, Fortran, Lisp, Prolog, Basic, Modula, Ada, Lean, Latex, BibTex, Mathematica, MatrixMarket, Julia, Gnuplot, SshConfig, EmailHeaders, Assembly, Matlab, Swift, Dart, Pascal, Delphi, TSql, PlSql, PostgreSql, MySql, Diff];

    /// <summary>The language for a file name or path, or null when there is none to colour it with.</summary>
    public static SyntaxLanguage? ForFile(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return null;
        }

        // A URL's query or fragment is not part of the file name.
        int cut = fileName.IndexOfAny(['?', '#']);
        string name = cut >= 0 ? fileName[..cut] : fileName;
        // The name alone can say it (Dockerfile, Makefile, .bashrc); a URL's last segment is the name too.
        string baseName = name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
        if (ByFileName.TryGetValue(baseName, out SyntaxLanguage? named))
        {
            return named;
        }

        string extension = Path.GetExtension(name);
        return extension.Length > 0 && ByExtension.TryGetValue(extension, out SyntaxLanguage? language) ? language : null;
    }

    /// <summary>
    /// Splits <paramref name="line"/> into coloured spans, appended to <paramref name="spans"/> (plain text is left out).
    /// <paramref name="inBlockComment"/> says whether the line starts inside a block comment; the result is whether the
    /// next line does.
    /// </summary>
    public static bool Tokenize(SyntaxLanguage language, string line, bool inBlockComment, List<SyntaxSpan> spans)
    {
        if (language.UnifiedDiff)
        {
            TokenizeDiffLine(line, spans);
            return false;
        }

        int i = 0;
        int length = line.Length;
        if (!inBlockComment && TryLeadingKey(language, line, spans, out int afterKey))
        {
            i = afterKey;
        }
        while (i < length)
        {
            if (inBlockComment)
            {
                string end = language.BlockComment!.Value.End;
                int close = line.IndexOf(end, i, StringComparison.Ordinal);
                int stop = close < 0 ? length : close + end.Length;
                spans.Add(new SyntaxSpan(i, stop - i, SyntaxKind.Comment));
                i = stop;
                inBlockComment = close < 0;
                continue;
            }

            char c = line[i];
            if (language.BlockComment is { } block && string.CompareOrdinal(line, i, block.Start, 0, block.Start.Length) == 0)
            {
                int close = line.IndexOf(block.End, i + block.Start.Length, StringComparison.Ordinal);
                int stop = close < 0 ? length : close + block.End.Length;
                spans.Add(new SyntaxSpan(i, stop - i, SyntaxKind.Comment));
                i = stop;
                inBlockComment = close < 0;
                continue;
            }

            if (c == '#' && language.PreprocessorDirectives && line.AsSpan(0, i).Trim().IsEmpty)
            {
                // "#include", "#region": the directive word is a keyword, the rest of the line is ordinary code.
                int stop = i + 1;
                while (stop < length && char.IsLetter(line[stop]))
                {
                    stop++;
                }

                spans.Add(new SyntaxSpan(i, stop - i, SyntaxKind.Keyword));
                i = stop;
                continue;
            }

            if (StartsLineComment(language, line, i))
            {
                spans.Add(new SyntaxSpan(i, length - i, SyntaxKind.Comment));
                return false;
            }

            if (language.StringQuotes.Contains(c) && language.TripleQuotes && i + 2 < length && line[i + 1] == c && line[i + 2] == c)
            {
                // Python """…""" or '''…''' on one line.
                int close = line.IndexOf(new string(c, 3), i + 3, StringComparison.Ordinal);
                int tripleStop = close < 0 ? length : close + 3;
                spans.Add(new SyntaxSpan(i, tripleStop - i, SyntaxKind.String));
                i = tripleStop;
                continue;
            }

            if (language.StringQuotes.Contains(c))
            {
                // C# @"…": backslashes are plain and a doubled quote stands for one quote; VB's "" is the same doubling.
                bool verbatim = language.VerbatimStrings && i > 0 && line[i - 1] == '@';
                int start = verbatim ? i - 1 : i;
                int stop = i + 1;
                while (stop < length)
                {
                    if (line[stop] == c)
                    {
                        if ((verbatim || language.DoubledQuotes) && stop + 1 < length && line[stop + 1] == c)
                        {
                            stop += 2;
                            continue;
                        }

                        break;
                    }

                    bool escaped = !verbatim && language.StringEscape != '\0' && line[stop] == language.StringEscape;
                    stop += escaped ? 2 : 1;
                }

                stop = Math.Min(length, stop + 1);
                spans.Add(new SyntaxSpan(start, stop - start, SyntaxKind.String));
                i = stop;
                continue;
            }

            if (char.IsDigit(c))
            {
                int stop = i + 1;
                bool decimalMantissa = true;
                while (stop < length && (char.IsLetterOrDigit(line[stop]) || line[stop] == '.' || line[stop] == '_'
                    // C++14 digit separators: 1'000'000.
                    || line[stop] == '\'' && stop + 1 < length && char.IsLetterOrDigit(line[stop + 1])))
                {
                    if (decimalMantissa && (line[stop] == 'e' || line[stop] == 'E') && stop + 2 < length
                        && (line[stop + 1] == '+' || line[stop + 1] == '-') && char.IsDigit(line[stop + 2]))
                    {
                        decimalMantissa = false;
                        stop += 2;
                        continue;
                    }

                    decimalMantissa &= char.IsDigit(line[stop]) || line[stop] == '.' || line[stop] == '_' || line[stop] == '\'';
                    stop++;
                }

                spans.Add(new SyntaxSpan(i, stop - i, SyntaxKind.Number));
                i = stop;
                continue;
            }

            if (char.IsLetter(c) || c == '_')
            {
                int stop = i + 1;
                while (stop < length && (char.IsLetterOrDigit(line[stop]) || line[stop] == '_' || line[stop] == '-' && language.HyphenatedWords))
                {
                    stop++;
                }

                // A name after a sigil ($process, $data) is a variable, not the keyword it spells.
                bool variable = i > 0 && language.VariableSigils.Contains(line[i - 1]);
                if (!variable && language.Keywords.Contains(line.Substring(i, stop - i)))
                {
                    spans.Add(new SyntaxSpan(i, stop - i, SyntaxKind.Keyword));
                }

                i = stop;
                continue;
            }

            i++;
        }

        return inBlockComment;
    }

    /// <summary>Colours one line of a unified diff: a header line as a keyword, an added or removed line whole, and a "no newline" marker as a comment.</summary>
    private static void TokenizeDiffLine(string line, List<SyntaxSpan> spans)
    {
        if (line.Length == 0)
        {
            return;
        }

        if (line.StartsWith('\\'))
        {
            spans.Add(new SyntaxSpan(0, line.Length, SyntaxKind.Comment));
            return;
        }

        if (DiffHeaderPrefixes.Any(prefix => line.StartsWith(prefix, StringComparison.Ordinal)))
        {
            spans.Add(new SyntaxSpan(0, line.Length, SyntaxKind.Keyword));
            return;
        }

        if (line[0] == '+')
        {
            spans.Add(new SyntaxSpan(0, line.Length, SyntaxKind.Added));
        }
        else if (line[0] == '-')
        {
            spans.Add(new SyntaxSpan(0, line.Length, SyntaxKind.Removed));
        }
    }

    /// <summary>
    /// The start of a key-value or section line: a <c>[section]</c> header, or the key before the delimiter (after the
    /// indentation and a YAML <c>- </c>). The key is coloured as a keyword; <paramref name="end"/> is where ordinary
    /// tokenizing resumes.
    /// </summary>
    private static bool TryLeadingKey(SyntaxLanguage language, string line, List<SyntaxSpan> spans, out int end)
    {
        end = 0;
        int start = 0;
        while (start < line.Length && char.IsWhiteSpace(line[start]))
        {
            start++;
        }

        if (start >= line.Length || StartsLineComment(language, line, start))
        {
            return false;
        }

        if (language.SectionHeaders && line[start] == '[')
        {
            int close = line.IndexOf(']', start);
            end = close < 0 ? line.Length : close + 1;
            spans.Add(new SyntaxSpan(start, end - start, SyntaxKind.Keyword));
            return true;
        }

        if (language.KeyDelimiter == '\0')
        {
            return false;
        }

        // A YAML list item: "- key: value".
        if (language.KeyDelimiter == ':' && line[start] == '-' && start + 1 < line.Length && line[start + 1] == ' ')
        {
            start += 2;
            while (start < line.Length && line[start] == ' ')
            {
                start++;
            }

            if (start >= line.Length)
            {
                return false;
            }
        }

        int keyEnd;
        if (line[start] == '"' || line[start] == '\'')
        {
            // A quoted key; the quotes are part of it.
            int close = line.IndexOf(line[start], start + 1);
            if (close < 0)
            {
                return false;
            }

            int delimiter = close + 1;
            while (delimiter < line.Length && line[delimiter] == ' ')
            {
                delimiter++;
            }

            if (delimiter >= line.Length || line[delimiter] != language.KeyDelimiter)
            {
                return false;
            }

            keyEnd = close + 1;
        }
        else
        {
            int delimiter = start;
            while (true)
            {
                delimiter = line.IndexOf(language.KeyDelimiter, delimiter);
                if (delimiter < 0)
                {
                    return false;
                }

                // A YAML ':' ends a key only before a space or the end of the line, so "http://x" is not a key.
                if (language.KeyDelimiter == '=' || delimiter + 1 >= line.Length || char.IsWhiteSpace(line[delimiter + 1]))
                {
                    break;
                }

                delimiter++;
            }

            keyEnd = delimiter;
            while (keyEnd > start && char.IsWhiteSpace(line[keyEnd - 1]))
            {
                keyEnd--;
            }

            if (keyEnd <= start)
            {
                return false;
            }
        }

        spans.Add(new SyntaxSpan(start, keyEnd - start, SyntaxKind.Keyword));
        end = keyEnd;
        return true;
    }

    private static bool StartsLineComment(SyntaxLanguage language, string line, int index)
    {
        var marker = language.LineComments.FirstOrDefault(candidate => string.Compare(line, index, candidate, 0, candidate.Length, StringComparison.OrdinalIgnoreCase) == 0);
        if (marker is null) return false;

        // "rem" must start the line's first word; the symbol markers may sit anywhere.
        if (char.IsLetter(marker[0])) return line.AsSpan(0, index).Trim().IsEmpty;
        return true;
    }
}
