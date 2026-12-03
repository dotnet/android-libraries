using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AndroidBinderator;

static class KotlinModuleNameNormalizer
{
	public static void Normalize (Stream aar, string moduleName)
	{
		// R8 regenerates the resource path from the module name in @kotlin.Metadata,
		// not from the (already Windows-safe) .kotlin_module entry in classes.jar.
		var normalized = moduleName.Replace (':', '_');
		if (normalized == moduleName)
			return;

		var original = Encoding.UTF8.GetBytes (moduleName);
		var replacement = Encoding.UTF8.GetBytes (normalized);

		using var archive = new ZipArchive (aar, ZipArchiveMode.Update, leaveOpen: true);
		var classes = archive.GetEntry ("classes.jar") ?? throw new InvalidDataException ("AAR is missing classes.jar.");
		using var jar = new ZipArchive (classes.Open (), ZipArchiveMode.Update);
		using var buffer = new MemoryStream ();
		foreach (var entry in jar.Entries) {
			if (!entry.FullName.EndsWith (".class", StringComparison.Ordinal))
				continue;

			using var stream = entry.Open ();
			buffer.SetLength (0);
			stream.CopyTo (buffer);
			var data = buffer.GetBuffer ().AsSpan (0, (int) buffer.Length);
			NormalizeConstantPool (stream, data, original, replacement);
		}
	}

	static void NormalizeConstantPool (Stream stream, ReadOnlySpan<byte> data, ReadOnlySpan<byte> original, ReadOnlySpan<byte> replacement)
	{
		// The constant pool follows the magic and version. Only change exact UTF-8 constants,
		// leaving bytecode and module-mangled member names untouched.
		var count = BinaryPrimitives.ReadUInt16BigEndian (data[8..]);
		var offset = 10;
		for (var i = 1; i < count; i++) {
			var tag = data[offset++];
			if (tag == 1) { // CONSTANT_Utf8
				var length = BinaryPrimitives.ReadUInt16BigEndian (data[offset..]);
				offset += 2;
				if (data.Slice (offset, length).SequenceEqual (original)) {
					stream.Position = offset;
					stream.Write (replacement);
				}
				offset += length;
				continue;
			}

			if (tag is 5 or 6) // Long and Double occupy two constant pool slots.
				i++;

			offset += tag switch {
				3 or 4 or 9 or 10 or 11 or 12 or 17 or 18 => 4,
				5 or 6 => 8,
				7 or 8 or 16 or 19 or 20 => 2,
				15 => 3,
				_ => throw new InvalidDataException ($"Unknown classfile constant pool tag: {tag}."),
			};
		}
	}
}
