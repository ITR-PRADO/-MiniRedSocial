using MiniRedSocial.Models;
using Neo4j.Driver;

namespace MiniRedSocial.Services;

public sealed class Neo4jService : IAsyncDisposable
{
    private readonly IDriver _driver;

    public Neo4jService(string? uri = null, string? user = null, string? password = null)
    {
        uri ??= Environment.GetEnvironmentVariable("NEO4J_URI") ?? "bolt://localhost:7687";
        user ??= Environment.GetEnvironmentVariable("NEO4J_USER") ?? "neo4j";
        password ??= Environment.GetEnvironmentVariable("NEO4J_PASSWORD") ?? "password123";

        _driver = GraphDatabase.Driver(uri, AuthTokens.Basic(user, password));
    }

    public async Task InitializeAsync()
    {
        // Crea restricción de unicidad para nombre
        const string constraint = "CREATE CONSTRAINT persona_nombre_unique IF NOT EXISTS FOR (p:Persona) REQUIRE p.nombre IS UNIQUE";
        await using var session = _driver.AsyncSession();
        await session.ExecuteWriteAsync(async tx =>
        {
            await tx.RunAsync(constraint);
        });
    }

    public async Task AddPersonAsync(string nombre, string ciudad, string hobby)
    {
        const string cypher = @"MERGE (p:Persona {nombre: $nombre})
SET p.ciudad = $ciudad, p.hobby = $hobby";

        await using var session = _driver.AsyncSession();
        await session.ExecuteWriteAsync(async tx =>
        {
            await tx.RunAsync(cypher, new { nombre, ciudad, hobby });
        });
    }

    public async Task<List<Person>> ListPeopleAsync()
    {
        const string cypher = "MATCH (p:Persona) RETURN p.nombre AS nombre, p.ciudad AS ciudad, p.hobby AS hobby ORDER BY nombre";
        await using var session = _driver.AsyncSession();
        var result = await session.ExecuteReadAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher);
            var list = new List<Person>();
            await foreach (var record in cursor)
            {
                list.Add(new Person
                {
                    Nombre = record["nombre"].As<string>(),
                    Ciudad = record["ciudad"].As<string?>() ?? string.Empty,
                    Hobby = record["hobby"].As<string?>() ?? string.Empty
                });
            }
            return list;
        });
        return result;
    }

    public async Task<Person?> FindPersonAsync(string nombre)
    {
        const string cypher = "MATCH (p:Persona {nombre: $nombre}) RETURN p.nombre AS nombre, p.ciudad AS ciudad, p.hobby AS hobby";
        await using var session = _driver.AsyncSession();
        return await session.ExecuteReadAsync<Person?>(async tx =>
        {
            var cursor = await tx.RunAsync(cypher, new { nombre });
            var list = await cursor.ToListAsync();
            if (list.Count == 0) return null;
            var record = list[0];
            return new Person
            {
                Nombre = record["nombre"].As<string>(),
                Ciudad = record["ciudad"].As<string?>() ?? string.Empty,
                Hobby = record["hobby"].As<string?>() ?? string.Empty
            };
        });
    }

    public async Task<bool> DeletePersonAsync(string nombre)
    {
        const string cypher = "MATCH (p:Persona {nombre: $nombre}) DETACH DELETE p RETURN count(p) AS c";
        await using var session = _driver.AsyncSession();
        var deleted = await session.ExecuteWriteAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher, new { nombre });
            var record = await cursor.SingleAsync();
            return record["c"].As<long>();
        });
        return deleted > 0;
    }

    public async Task<bool> CreateFriendshipAsync(string nombreA, string nombreB)
    {
        if (string.Equals(nombreA, nombreB, StringComparison.OrdinalIgnoreCase))
            return false;

        const string cypher = @"MATCH (a:Persona {nombre: $a}), (b:Persona {nombre: $b})
MERGE (a)-[:AMIGO_DE]->(b)
MERGE (b)-[:AMIGO_DE]->(a)
RETURN 1";

        await using var session = _driver.AsyncSession();
        await session.ExecuteWriteAsync(async tx =>
        {
            await tx.RunAsync(cypher, new { a = nombreA, b = nombreB });
        });
        return true;
    }

    public async Task<int> DeleteFriendshipAsync(string nombreA, string nombreB)
    {
        const string cypher = @"MATCH (a:Persona {nombre: $a})-[r:AMIGO_DE]->(b:Persona {nombre: $b}) DELETE r
WITH count(r) AS c1
MATCH (b:Persona {nombre: $b})-[r2:AMIGO_DE]->(a:Persona {nombre: $a}) DELETE r2
WITH c1, count(r2) AS c2
RETURN c1 + c2 AS eliminadas";

        await using var session = _driver.AsyncSession();
        var n = await session.ExecuteWriteAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher, new { a = nombreA, b = nombreB });
            var rec = await cursor.SingleAsync();
            return (int)rec["eliminadas"].As<long>();
        });
        return n;
    }

    public async Task<List<string>> ListFriendsAsync(string nombre)
    {
        const string cypher = @"MATCH (:Persona {nombre: $nombre})-[:AMIGO_DE]-(amigo:Persona)
RETURN DISTINCT amigo.nombre AS nombre ORDER BY nombre";
        await using var session = _driver.AsyncSession();
        var names = await session.ExecuteReadAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher, new { nombre });
            var list = new List<string>();
            await foreach (var r in cursor)
                list.Add(r["nombre"].As<string>());
            return list;
        });
        return names;
    }

    public async Task<List<string>> RecommendByCityAsync(string nombre)
    {
        const string cypher = @"MATCH (p:Persona {nombre: $nombre})
MATCH (candidato:Persona {ciudad: p.ciudad})
WHERE candidato <> p AND NOT (p)-[:AMIGO_DE]-(candidato)
RETURN candidato.nombre AS nombre ORDER BY nombre";
        await using var session = _driver.AsyncSession();
        var names = await session.ExecuteReadAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher, new { nombre });
            var list = new List<string>();
            await foreach (var r in cursor)
                list.Add(r["nombre"].As<string>());
            return list;
        });
        return names;
    }

    public async Task<List<string>> RecommendByHobbyAsync(string nombre)
    {
        const string cypher = @"MATCH (p:Persona {nombre: $nombre})
MATCH (candidato:Persona {hobby: p.hobby})
WHERE candidato <> p AND NOT (p)-[:AMIGO_DE]-(candidato)
RETURN candidato.nombre AS nombre ORDER BY nombre";
        await using var session = _driver.AsyncSession();
        var names = await session.ExecuteReadAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher, new { nombre });
            var list = new List<string>();
            await foreach (var r in cursor)
                list.Add(r["nombre"].As<string>());
            return list;
        });
        return names;
    }

    public async Task<(long totalPersonas, long totalAmistades)> GetStatsAsync()
    {
        const string cypher = @"CALL {
  WITH 1 AS x
  MATCH (p:Persona)
  RETURN count(p) AS totalPersonas
}
CALL {
  WITH 1 AS x
  MATCH (a:Persona)-[:AMIGO_DE]-(b:Persona)
  WHERE id(a) < id(b)
  RETURN count(*) AS totalAmistades
}
RETURN totalPersonas, totalAmistades";

        await using var session = _driver.AsyncSession();
        var tuple = await session.ExecuteReadAsync(async tx =>
        {
            var cursor = await tx.RunAsync(cypher);
            var rec = await cursor.SingleAsync();
            return (rec["totalPersonas"].As<long>(), rec["totalAmistades"].As<long>());
        });
        return tuple;
    }

    public async ValueTask DisposeAsync()
    {
        await _driver.DisposeAsync();
    }
}
