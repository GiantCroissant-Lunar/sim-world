// Global Mapperly configuration for SimWorld domain model mapping.
// RFC-021: Schema-Driven Domain Model Architecture

using Riok.Mapperly.Abstractions;

[assembly: MapperDefaults(
    EnumMappingStrategy = EnumMappingStrategy.ByName,
    EnumMappingIgnoreCase = false,
    ThrowOnMappingNullMismatch = true,
    ThrowOnPropertyMappingNullMismatch = false,
    UseReferenceHandling = false,
    UseDeepCloning = false,
    RequiredMappingStrategy = RequiredMappingStrategy.Both
)]
