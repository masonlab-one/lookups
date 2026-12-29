using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MasonLab.Lookups;

/// <summary>Registers lookup providers, enum sets and the scope. Returned by <see cref="LookupServiceCollectionExtensions.AddLookups"/>.</summary>
public sealed class LookupsBuilder
{
    internal LookupsBuilder(IServiceCollection services) => Services = services;

    /// <summary>The service collection, for registrations of your own.</summary>
    public IServiceCollection Services { get; }

    /// <summary>
    /// Serves <typeparamref name="TEnum"/> as the set <paramref name="key"/> (see <see cref="EnumLookups.From{TEnum}"/>).
    /// <paramref name="labels"/> replaces the label of the members it names. <paramref name="valuesByName"/> values
    /// this set by member name (<c>true</c>) or by number (<c>false</c>); left out, the set follows
    /// <see cref="LookupOptions.EnumValuesByName"/>. <paramref name="keepRetired"/> keeps this set's retired members as
    /// label-only entries (<c>true</c>) or leaves them out (<c>false</c>); left out, the set follows
    /// <see cref="LookupOptions.KeepRetiredEnumMembers"/>.
    /// </summary>
    public LookupsBuilder AddEnum<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] TEnum>(
        string key,
        IReadOnlyDictionary<string, string>? labels = null,
        Func<TEnum, bool>? isRetired = null,
        Func<TEnum, IReadOnlyDictionary<string, string>?>? attributes = null,
        bool? valuesByName = null,
        bool? keepRetired = null)
        where TEnum : struct, Enum
    {
        if (!LookupKeys.IsWellFormed(key))
        {
            throw new ArgumentException($"'{key}' is not a well-formed lookup set key.", nameof(key));
        }

        Services.AddSingleton(new EnumLookupSet(key, keep =>
        {
            var entries = EnumLookups.From(isRetired, attributes, keep);
            return labels is null ? entries : EnumLookups.Relabel(entries, labels);
        }, valuesByName, keepRetired));
        Services.TryAddEnumerable(ServiceDescriptor.Singleton<ILookupProvider, EnumLookupProvider>());
        return this;
    }

    /// <summary>
    /// Adds a provider of shared sets. Use <see cref="ServiceLifetime.Scoped"/> for one that reads a database through a
    /// scoped context; its sets are still cached for everyone.
    /// </summary>
    public LookupsBuilder AddProvider<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TProvider>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TProvider : class, ILookupProvider
    {
        Services.TryAddEnumerable(ServiceDescriptor.Describe(typeof(ILookupProvider), typeof(TProvider), lifetime));
        return this;
    }

    /// <summary>Adds a provider of sets that differ per scope (see <see cref="IScopedLookupProvider"/>).</summary>
    public LookupsBuilder AddScopedProvider<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TProvider>(ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where TProvider : class, IScopedLookupProvider
    {
        Services.TryAddEnumerable(ServiceDescriptor.Describe(typeof(IScopedLookupProvider), typeof(TProvider), lifetime));
        return this;
    }

    /// <summary>Names the current scope for scoped sets. Replaces any scope registered before.</summary>
    public LookupsBuilder AddScope<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TScope>()
        where TScope : class, ILookupScope
    {
        Services.Replace(ServiceDescriptor.Scoped<ILookupScope, TScope>());
        return this;
    }

    /// <summary>
    /// Names the current scope with a function of the request's services, such as the user's organization claim. The
    /// function runs on every read, so a job that switches tenant within one service scope reads each tenant's sets.
    /// </summary>
    public LookupsBuilder AddScope(Func<IServiceProvider, string?> current)
    {
        ArgumentNullException.ThrowIfNull(current);
        Services.Replace(ServiceDescriptor.Scoped<ILookupScope>(services => new DelegateLookupScope(services, current)));
        return this;
    }
}
