using System;
using Android.Runtime;
using Android.Gms.Extensions;

namespace Firebase.Storage
{
    public partial class FileDownloadTask
    {
        protected override unsafe global::Java.Lang.Object RawResult {
            [Register ("getResult", "()Ljava/lang/Object;", "GetGetRawResultHandler")]
            get {
                const string __id = "getResult.()Ljava/lang/Object;";
                var result = _members.InstanceMethods.InvokeVirtualObjectMethod (__id, this, null);
                return global::Java.Lang.Object.GetObject<global::Java.Lang.Object> (result.Handle, JniHandleOwnership.TransferLocalRef);
            }
        }
    }

    public partial class StreamDownloadTask
    {
        protected override unsafe global::Java.Lang.Object RawResult {
            [Register ("getResult", "()Ljava/lang/Object;", "GetGetRawResultHandler")]
            get {
                const string __id = "getResult.()Ljava/lang/Object;";
                var result = _members.InstanceMethods.InvokeVirtualObjectMethod (__id, this, null);
                return global::Java.Lang.Object.GetObject<global::Java.Lang.Object> (result.Handle, JniHandleOwnership.TransferLocalRef);
            }
        }
    }

    public partial class UploadTask
    {
        protected override unsafe global::Java.Lang.Object RawResult {
            [Register ("getResult", "()Ljava/lang/Object;", "GetGetRawResultHandler")]
            get {
                const string __id = "getResult.()Ljava/lang/Object;";
                var result = _members.InstanceMethods.InvokeVirtualObjectMethod (__id, this, null);
                return global::Java.Lang.Object.GetObject<global::Java.Lang.Object> (result.Handle, JniHandleOwnership.TransferLocalRef);
            }
        }
    }

    public partial class StorageReference
    {
        public System.Threading.Tasks.Task DeleteAsync ()
        {
            return Delete ().AsAsync ();
        }

        // public System.Threading.Tasks.Task<byte []> GetBytesAsync (long l)
        // {
        //     return GetBytes (l).AsAsync<byte []> ();
        // }

         public System.Threading.Tasks.Task<Android.Net.Uri> GetDownloadUrlAsync ()
         {
             return GetDownloadUrl ().AsAsync<Android.Net.Uri> ();
         }
    }

}

