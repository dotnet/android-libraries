using System;
using Android.Runtime;

namespace Android.Gms.Vision.Barcodes
{
    public partial class Barcode
    {
        public BarcodeFormat Format {
            get {
                return (BarcodeFormat)_Format;
            }
        }

        public BarcodeValueFormat ValueFormat {
            get {
                return (BarcodeValueFormat)_ValueFormat;
            }
        }
    }
}

namespace Android.Gms.Vision.Faces
{
	public partial class FaceDetector
	{
		// Metadata.xml XPath method reference: path="/api/package[@name='com.google.android.gms.vision.face']/class[@name='FaceDetector']/method[@name='finalize' and count(parameter)=0]"
		[Register("finalize", "()V", "")]
		protected new unsafe void Dispose()
		{
			const string __id = "finalize.()V";
			_members.InstanceMethods.InvokeVirtualVoidMethod(__id, this, null);
			base.Dispose();
		}

	}
}

