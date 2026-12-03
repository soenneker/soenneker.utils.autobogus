using System;
using Soenneker.Gen.Reflection;
using Soenneker.Reflection.Cache.Types;
using Soenneker.Utils.AutoBogus.Enums;
using Soenneker.Utils.AutoBogus.Extensions;

namespace Soenneker.Utils.AutoBogus.Utils;

internal static class GenericTypeUtil
{
    [global::System.Diagnostics.CodeAnalysis.RequiresUnreferencedCode("Runtime reflection requires members that trimming may remove. Use statically registered metadata instead.")]
    internal static (CachedType?, GenericCollectionType?) GetGenericCollectionType(CachedType cachedType, GeneratedTypePlan? plan = null)
    {
        if (plan != null && (plan.Traits & GeneratedTypeTraits.ConstructedGenericType) == 0 && plan.ImplementsGenericInterface() == false)
            return (null, null);

        var interfaces = plan?.InterfaceCount == 0 ? Array.Empty<CachedType>() : cachedType.GetCachedInterfaces()!;
        var genericType = cachedType.IsGenericType ? cachedType : null;
        if (interfaces.Length == 0 && genericType == null)
            return (null, null);

        return interfaces.GetTypeOfGenericCollectionFromInterfaceTypes(genericType);
    }
}