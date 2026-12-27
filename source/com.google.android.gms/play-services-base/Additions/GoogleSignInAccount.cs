using System;
using System.Threading.Tasks;
using Android.Gms.Extensions;
using Android.Runtime;

namespace Android.Gms.Auth.Api.SignIn
{
    public partial class GoogleSignInAccount 
    {
        // Metadata.xml XPath method reference: path="/api/package[@name='com.google.android.gms.auth.api.signin']/class[@name='GoogleSignInAccount']/method[@name='describeContents' and count(parameter)=0]"
        [Register("describeContents", "()I", "")]
        public unsafe int DescribeContents()
        {
            const string __id = "describeContents.()I";
            return _members.InstanceMethods.InvokeVirtualInt32Method(__id, this, null);
        }
    }
}