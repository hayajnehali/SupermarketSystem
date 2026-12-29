using Supermarket.Application.Shared.Abstractions;

namespace Central.Application.Abstractions;

/// <summary>
/// Commits all changes tracked by the scoped Central persistence context.
/// Repositories stage changes; application services define the save boundary.
/// </summary>
public interface ICentralUnitOfWork : IUnitOfWork;
