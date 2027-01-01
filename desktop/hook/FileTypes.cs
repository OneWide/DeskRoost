using System;
using System.Collections.Generic;

// Shared by the desktop and Codex hook. Keep category IDs aligned with
// art/lib/catalog.mjs. The lookup never opens the named file.
internal static class FileTypes {
    static readonly Dictionary<string,string> Types = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    static void Register(string id, string hints) {
        foreach (string hint in hints.Split(' ')) Types.Add(hint,id);
    }
    static FileTypes() {
        Register("python", ".py .pyw .pyi .ipynb");
        Register("rust", ".rs");
        Register("java", ".java");
        Register("docs", ".doc .docx .odt .rtf .txt .pages");
        Register("art", ".png .jpg .jpeg .webp .kra .psd .ora .heic .avif .gif");
        Register("react", ".jsx .tsx");
        Register("bash", ".sh .bash .bashrc");
        Register("nextjs", "next.config.js next.config.mjs next.config.ts");
        Register("lua", ".lua .luau");
        Register("c", ".c .h");
        Register("assembly", ".asm .s .inc");
        Register("verilog", ".v .vh .sv .svh");
        Register("vhdl", ".vhd .vhdl");
        Register("arduino", ".ino .pde");
        Register("cpp", ".cpp .hpp .cxx .cc .hh .hxx");
        Register("csharp", ".cs .csx");
        Register("go", ".go");
        Register("zig", ".zig .zon");
        Register("nim", ".nim .nims");
        Register("latex", ".tex .ltx .sty .cls .bib");
        Register("markdown", ".md .markdown .mdx");
        Register("typst", ".typ");
        Register("javascript", ".js .mjs .cjs");
        Register("typescript", ".ts .mts .cts");
        Register("html", ".html .htm .xhtml");
        Register("css", ".css .scss .sass .less");
        Register("vue", ".vue");
        Register("svelte", ".svelte");
        Register("php", ".php .phtml");
        Register("sql", ".sql .psql .sqlite");
        Register("r", ".r .rmd");
        Register("julia", ".jl");
        Register("matlab", ".m .mlx");
        Register("ruby", ".rb .rake .gemspec");
        Register("swift", ".swift");
        Register("kotlin", ".kt .kts");
        Register("dart", ".dart");
        Register("objc", ".mm");
        Register("scala", ".scala .sc");
        Register("clojure", ".clj .cljs .cljc .edn");
        Register("groovy", ".groovy .gradle");
        Register("elixir", ".ex .exs");
        Register("erlang", ".erl .hrl");
        Register("haskell", ".hs .lhs");
        Register("fsharp", ".fs .fsx .fsi");
        Register("ocaml", ".ml .mli");
        Register("perl", ".pl .pm .t");
        Register("pascal", ".pas .pp .dpr");
        Register("fortran", ".f .for .f90 .f95 .f03 .f08");
        Register("pdf", ".pdf");
        Register("lisp", ".lisp .lsp .cl");
        Register("scheme", ".scm .ss .sld");
        Register("prolog", ".pro .prolog");
        Register("solidity", ".sol");
        Register("gdscript", ".gd .gdshader");
        Register("glsl", ".glsl .vert .frag .comp");
        Register("haxe", ".hx");
        Register("notebook", ".qmd");
        Register("tcl", ".tcl .tk");
        Register("fish", ".fish");
        Register("zsh", ".zsh .zshrc");
        Register("docker", "dockerfile .dockerfile");
        Register("yaml", ".yaml .yml");
        Register("json", ".json .jsonc .jsonl");
        Register("slides", ".ppt .pptx .odp .key");
        Register("sheets", ".xls .xlsx .csv .tsv .ods");
        Register("audio", ".wav .mp3 .ogg .flac .m4a");
        Register("midi", ".mid .midi .musicxml .mscz");
        Register("video", ".mp4 .mov .mkv .webm .prproj .m4v");
        Register("model", ".blend .obj .fbx .glb .gltf .stl");
        Register("vector", ".svg .ai .fig .eps");
        Register("translation", ".po .pot .xliff .xlf");
    }
    internal static IEnumerable<string> Identify(string path) {
        if (path.Length > 4096 || path.IndexOf('\0') >= 0) yield break;
        string name = path.Substring(Math.Max(path.LastIndexOf('/'),path.LastIndexOf('\\')) + 1);
        int dot = name.LastIndexOf('.');
        string ext = (dot < 0 ? "" : name.Substring(dot)).ToLowerInvariant();
        if (ext == ".tsx" || ext == ".jsx") {
            yield return ext == ".tsx" ? "typescript" : "javascript";
            yield return "react";
            yield break;
        }
        string id;
        if (!Types.TryGetValue(name,out id) && !Types.TryGetValue(ext,out id)) yield break;
        if (id=="latex" || id=="markdown" || id=="pdf" || id=="typst") yield return "docs";
        yield return id;
    }
}
