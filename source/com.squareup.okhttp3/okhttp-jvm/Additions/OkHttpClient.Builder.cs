using System;

namespace Square.OkHttp3
{
    partial class OkHttpClient
    {
        partial class Builder
        {
            public Builder AddInterceptor(Func<IInterceptorChain, Response> interceptor)
            {
                return AddInterceptor(new InterceptorImpl(interceptor));
            }

            public Builder AddNetworkInterceptor(Func<IInterceptorChain, Response> interceptor)
            {
                return AddNetworkInterceptor(new InterceptorImpl(interceptor));
            }

            private class InterceptorImpl : Java.Lang.Object, IInterceptor
            {
                private readonly Func<IInterceptorChain, Response> interceptor;

                public InterceptorImpl(Func<IInterceptorChain, Response> interceptor)
                {
                    this.interceptor = interceptor;
                }

                public Response Intercept(IInterceptorChain chain)
                {
                    return interceptor(chain);
                }
            }
        }
    }
}
