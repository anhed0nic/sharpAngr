using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection
{
    public static class ServiceProviderExtensions
    {
        public static IEnumerable<T> GetServices<T>(this IServiceProvider serviceProvider)
        {
            return ServiceProviderServiceExtensions.GetServices<T>(serviceProvider);
        }
    }
}

