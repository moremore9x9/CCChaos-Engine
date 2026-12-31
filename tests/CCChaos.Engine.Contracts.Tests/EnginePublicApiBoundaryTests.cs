using System.Reflection;
using CCChaos.Engine.World;
using Xunit;

namespace CCChaos.Engine.Contracts.Tests;

/// <summary>
/// Garante que a API pública da Engine permaneça técnica e independente de conceitos do CCChaos
/// ou de qualquer assembly consumidor (amostra/jogo).
/// </summary>
public sealed class EnginePublicApiBoundaryTests
{
    private static readonly Assembly EngineAssembly = typeof(WorldState).Assembly;

    private static readonly string[] ForbiddenDomainFragments =
    [
        "Demo", "Farm", "Crop", "Fish", "Forag", "Stardew", "Sprinkler", "Greenhouse",
        "Wallet", "Shipping", "Npc", "Weather", "Season", "Calendar", "Hotbar",
        "Economy", "Quest", "ShippingBin", "Backpack", "FruitTree", "Mine",
        "PortabilitySample",
    ];

    [Fact]
    public void EngineAssemblyDoesNotReferenceGameOrSampleAssemblies()
    {
        string[] references = EngineAssembly.GetReferencedAssemblies()
            .Select(name => name.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain("CCChaos.Game", references);
        Assert.DoesNotContain("CCChaos.Engine.PortabilitySample", references);
        Assert.DoesNotContain(references, name => name.StartsWith("CCChaos.Gameplay.", StringComparison.Ordinal));
    }

    [Fact]
    public void PublicTypesLiveInEngineNamespacesAndUseOnlyEngineOrFrameworkTypes()
    {
        string[] allowedAssemblies = ["CCChaos.Engine", "System.Runtime", "System.Private.CoreLib", "netstandard"];
        Type[] exported = EngineAssembly.GetExportedTypes();
        Assert.NotEmpty(exported);

        foreach (Type type in exported)
        {
            Assert.StartsWith("CCChaos.Engine", type.Namespace ?? string.Empty, StringComparison.Ordinal);

            var exposed = new List<Type>();
            AddType(exposed, type.BaseType);
            exposed.AddRange(type.GetInterfaces());
            foreach (MemberInfo member in PublicMembers(type))
            {
                switch (member)
                {
                    case FieldInfo field:
                        AddType(exposed, field.FieldType);
                        break;
                    case PropertyInfo property:
                        AddType(exposed, property.PropertyType);
                        break;
                    case EventInfo @event:
                        AddType(exposed, @event.EventHandlerType);
                        break;
                    case MethodBase method:
                        AddType(exposed, method is MethodInfo methodInfo ? methodInfo.ReturnType : null);
                        foreach (ParameterInfo parameter in method.GetParameters())
                            AddType(exposed, parameter.ParameterType);
                        break;
                }
            }

            foreach (Type used in exposed)
            foreach (Type leaf in Flatten(used))
            {
                if (leaf.IsGenericParameter || leaf.IsByRefLike || leaf.IsPointer) continue;
                string? assemblyName = leaf.Assembly.GetName().Name;
                Assert.True(allowedAssemblies.Contains(assemblyName, StringComparer.Ordinal)
                    || assemblyName?.StartsWith("System.", StringComparison.Ordinal) == true
                    || assemblyName?.StartsWith("MonoGame.Framework", StringComparison.Ordinal) == true,
                    $"Tipo público da Engine expõe '{leaf.FullName}' do assembly '{assemblyName}'.");
            }
        }
    }

    [Fact]
    public void PublicApiIdentifiersDoNotExposeCcChaosDomainConcepts()
    {
        foreach (Type type in EngineAssembly.GetExportedTypes())
        {
            AssertNoForbiddenFragment(type.Name, $"tipo {type.FullName}");
            foreach (MemberInfo member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance
                         | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (member is MethodInfo { IsSpecialName: true }) continue;
                AssertNoForbiddenFragment(member.Name, $"{type.FullName}.{member.Name}");
            }
        }
    }

    private static IEnumerable<MemberInfo> PublicMembers(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        foreach (FieldInfo field in type.GetFields(flags)) yield return field;
        foreach (PropertyInfo property in type.GetProperties(flags)) yield return property;
        foreach (EventInfo @event in type.GetEvents(flags)) yield return @event;
        foreach (ConstructorInfo constructor in type.GetConstructors(flags)) yield return constructor;
        foreach (MethodInfo method in type.GetMethods(flags)) yield return method;
    }

    private static void AddType(List<Type> target, Type? type)
    {
        if (type is not null) target.Add(type);
    }

    private static IEnumerable<Type> Flatten(Type type)
    {
        if (type.HasElementType)
        {
            yield return type;
            foreach (Type nested in Flatten(type.GetElementType()!)) yield return nested;
            yield break;
        }
        yield return type;
        if (!type.IsGenericType) yield break;
        foreach (Type argument in type.GetGenericArguments())
        foreach (Type nested in Flatten(argument)) yield return nested;
    }

    private static void AssertNoForbiddenFragment(string identifier, string location)
    {
        foreach (string fragment in ForbiddenDomainFragments)
            Assert.False(identifier.Contains(fragment, StringComparison.Ordinal),
                $"Identificador público da Engine expõe domínio do CCChaos: '{identifier}' ({location}), fragmento '{fragment}'.");
    }
}
