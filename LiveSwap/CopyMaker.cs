using System;
using System.Collections.Generic;
using System.IO;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace LiveSwap
{
    // Makes a copy of a mod's DLL that can be loaded while an older one is still in memory.
    //
    // The game can't unload a DLL, and two with the same name get mixed up, so each copy gets a name
    // of its own (KittyTarot-639012345678901234). The names inside it stay the same. Line numbers for
    // error messages (the .pdb) have to be written again along with it, since they belong to one exact DLL.
    internal static class CopyMaker
    {
        internal sealed class Copy
        {
            public byte[] Dll;
            public byte[] Symbols;   // null without line numbers
        }

        // look gets to read the DLL before it's copied, and throws if it isn't what it should be.
        // symbols may be null. searchFolders: where the DLLs it uses are.
        public static Copy Make(byte[] dll, byte[] symbols, IEnumerable<string> searchFolders, Action<AssemblyDefinition> look)
        {
            using (var resolver = new DefaultAssemblyResolver())
            {
                foreach (string folder in searchFolders)
                {
                    resolver.AddSearchDirectory(folder);
                }
                var reading = new ReaderParameters { AssemblyResolver = resolver };
                if (symbols != null)
                {
                    reading.ReadSymbols = true;
                    reading.SymbolReaderProvider = new PortablePdbReaderProvider();
                    reading.SymbolStream = new MemoryStream(symbols);
                }
                using (AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(dll), reading))
                {
                    look(assembly);
                    assembly.Name.Name = $"{assembly.Name.Name}-{DateTime.UtcNow.Ticks}";

                    var newDll = new MemoryStream();
                    var newSymbols = new MemoryStream();
                    var writing = new WriterParameters();
                    if (symbols != null)
                    {
                        writing.WriteSymbols = true;
                        writing.SymbolWriterProvider = new PortablePdbWriterProvider();
                        writing.SymbolStream = newSymbols;
                    }
                    assembly.Write(newDll, writing);
                    return new Copy { Dll = newDll.ToArray(), Symbols = symbols != null ? newSymbols.ToArray() : null };
                }
            }
        }
    }
}
