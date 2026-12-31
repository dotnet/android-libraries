#nullable restore
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Android.Runtime;
using Java.Interop;


namespace AndroidX.Media3.ExoPlayer.Hls.Playlist 
{

	public abstract partial class HlsPlaylist
    {
		[Experimental("UnstableApi")]
		public unsafe global::Java.Lang.Object? Copy (global::System.Collections.Generic.IList<global::AndroidX.Media3.Common.StreamKey>? streamKeys)
		{
            throw new NotImplementedException();
        }
    }
}