using System;
using System.IO;
using System.IO.Compression;
using AndroidBinderator;
using Xunit;

namespace Xamarin.AndroidBinderator.Tests;

public class KotlinModuleNameNormalizerTests
{
	[Fact]
	public void NormalizesModuleConstantWithoutChangingOtherEntries ()
	{
		// Classfile header and constants: a Long (two slots), the module name, and a similar string.
		byte[] header = Convert.FromHexString ("CAFEBABE000000340005050000000000000000");
		using var aarStream = new MemoryStream ();
		using (var aar = new ZipArchive (aarStream, ZipArchiveMode.Create, leaveOpen: true)) {
			WriteEntry (aar, "AndroidManifest.xml", "manifest"u8.ToArray ());
			using var jar = new ZipArchive (aar.CreateEntry ("classes.jar").Open (), ZipArchiveMode.Create);
			WriteEntry (jar, "Sample.class", [.. header, .. "\u0001\0\u000ba:b-example\u0001\0\u000ca:b-examples"u8]);
			WriteEntry (jar, "META-INF/a_b-example.kotlin_module", "module data"u8.ToArray ());
		}

		KotlinModuleNameNormalizer.Normalize (aarStream, "a:b-example");
		KotlinModuleNameNormalizer.Normalize (aarStream, "a:b-example");

		using var result = new ZipArchive (aarStream, ZipArchiveMode.Read);
		Assert.Equal ("manifest"u8.ToArray (), ReadEntry (result, "AndroidManifest.xml"));
		using var classes = new ZipArchive (result.GetEntry ("classes.jar").Open (), ZipArchiveMode.Read);
		Assert.Equal ([.. header, .. "\u0001\0\u000ba_b-example\u0001\0\u000ca:b-examples"u8], ReadEntry (classes, "Sample.class"));
		Assert.Equal ("module data"u8.ToArray (), ReadEntry (classes, "META-INF/a_b-example.kotlin_module"));
	}

	static void WriteEntry (ZipArchive archive, string name, byte[] bytes)
	{
		using var stream = archive.CreateEntry (name).Open ();
		stream.Write (bytes);
	}

	static byte[] ReadEntry (ZipArchive archive, string name)
	{
		using var stream = archive.GetEntry (name).Open ();
		using var buffer = new MemoryStream ();
		stream.CopyTo (buffer);
		return buffer.ToArray ();
	}
}
