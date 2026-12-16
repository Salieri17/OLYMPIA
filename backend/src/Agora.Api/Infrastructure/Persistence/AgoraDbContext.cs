using Microsoft.EntityFrameworkCore;

namespace Agora.Api.Infrastructure.Persistence;

/// <summary>
/// Contexto raíz de persistencia. Todavía no contiene entidades: las tablas
/// se incorporarán con migraciones versionadas a partir de la Fase 1.
/// </summary>
public sealed class AgoraDbContext(DbContextOptions<AgoraDbContext> options) : DbContext(options);
