#if !MOONWELL_LUA
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace Moonwell.Build
{
    /// <summary>
    /// What a map's code asks of the input package, read from its built assemblies' metadata without loading them, written once:
    /// the build installs the keyboard, listens for the mouse and for its moves by these rules, and a simulation installs its fake
    /// input world by the same ones, so a key or a click reaches a map's code in a test as it does in the game.
    /// </summary>
    internal static class InputUse
    {
        /// <summary>Whether the code names the keyboard (<c>Keyboard</c> or <c>IKeyWatch</c>), which only then listens to the keys.</summary>
        /// <param name="assemblies">The map's built assembly and the libraries of its own, as paths.</param>
        internal static bool NamesKeyboard(IEnumerable<string> assemblies)
        {
            return Names(assemblies, "Keyboard") || Names(assemblies, "IKeyWatch");
        }

        /// <summary>Whether the code names the mouse (<c>Mouse</c> or <c>IMouseWatch</c>), which only then listens to the mouse.</summary>
        /// <param name="assemblies">The map's built assembly and the libraries of its own, as paths.</param>
        internal static bool NamesMouse(IEnumerable<string> assemblies)
        {
            return Names(assemblies, "Mouse") || Names(assemblies, "IMouseWatch");
        }

        /// <summary>
        /// Whether the code needs the mouse's move events: it reads a mouse's synced position (a member reference to <c>Mouse.X</c>,
        /// <c>Y</c>, <c>Position</c> or <c>HasPosition</c>), which only the moves keep up to date between presses, or it has a method
        /// named <c>OnMouseMoved</c>. A press, a release, <c>IsDown</c>, the cursor and the machine-local reads need none. A read
        /// inside a press reaction counts too, as the build cannot tell where it is read. Code that calls <c>Mouse.TrackMoves</c>
        /// needs none from the start: it listens for the moves of the player it names while it holds them, and what reads the
        /// position or writes <c>OnMouseMoved</c> is served then.
        /// </summary>
        /// <param name="assemblies">The map's built assembly and the libraries of its own, as paths.</param>
        internal static bool NeedsMouseMoves(IEnumerable<string> assemblies)
        {
            foreach (var path in assemblies)
            {
                if (TracksMouseMoves(path))
                {
                    return false;
                }
            }

            foreach (var path in assemblies)
            {
                if (ReadsMouseMoves(path))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TracksMouseMoves(string assemblyPath)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != HandleKind.TypeReference)
                {
                    continue;
                }

                var type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
                if (metadata.GetString(type.Name) == "Mouse" && metadata.GetString(type.Namespace) == "Moonwell" && metadata.GetString(member.Name) == "TrackMoves")
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Names(IEnumerable<string> assemblies, string name)
        {
            foreach (var path in assemblies)
            {
                if (HasTypeReference(path, "Moonwell", name))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasTypeReference(string assemblyPath, string ns, string name)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.TypeReferences)
            {
                var reference = metadata.GetTypeReference(handle);
                if (metadata.GetString(reference.Name) == name && metadata.GetString(reference.Namespace) == ns)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ReadsMouseMoves(string assemblyPath)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != HandleKind.TypeReference)
                {
                    continue;
                }

                var type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
                if (metadata.GetString(type.Name) != "Mouse" || metadata.GetString(type.Namespace) != "Moonwell")
                {
                    continue;
                }

                var name = metadata.GetString(member.Name);
                if (name == "get_X" || name == "get_Y" || name == "get_Position" || name == "get_HasPosition")
                {
                    return true;
                }
            }

            foreach (var handle in metadata.MethodDefinitions)
            {
                var name = metadata.GetString(metadata.GetMethodDefinition(handle).Name);
                if (name == "OnMouseMoved" || name.EndsWith(".OnMouseMoved", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
#endif
