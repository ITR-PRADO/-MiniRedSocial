using MiniRedSocial.Services;
using Neo4j.Driver;

static string ReadNonEmpty(string prompt)
{
    while (true)
    {
        Console.Write(prompt);
        var input = Console.ReadLine()?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(input)) return input;
        Console.WriteLine("Valor requerido. Intenta nuevamente.");
    }
}

static void ShowMenu()
{
    Console.WriteLine("=== MINI RED SOCIAL ===");
    Console.WriteLine("1. Agregar persona");
    Console.WriteLine("2. Listar todas las personas");
    Console.WriteLine("3. Buscar persona");
    Console.WriteLine("4. Crear amistad");
    Console.WriteLine("5. Ver amigos de una persona");
    Console.WriteLine("6. Eliminar amistad");
    Console.WriteLine("7. Recomendaciones por ciudad");
    Console.WriteLine("8. Recomendaciones por hobby");
    Console.WriteLine("9. Estadísticas");
    Console.WriteLine("0. Salir");
}

await using var neo = new Neo4jService();
try
{
    await neo.InitializeAsync();
}
catch (Exception ex)
{
    Console.WriteLine("Aviso: no fue posible inicializar Neo4j (¿está corriendo?): " + ex.Message);
}

while (true)
{
    Console.WriteLine();
    ShowMenu();
    Console.Write("Selecciona una opción: ");
    var option = Console.ReadLine();
    Console.WriteLine();

    try
    {
        switch (option)
        {
            case "1":
            {
                var nombre = ReadNonEmpty("Nombre: ");
                var ciudad = ReadNonEmpty("Ciudad: ");
                var hobby = ReadNonEmpty("Hobby (propiedad personalizada): ");
                await neo.AddPersonAsync(nombre, ciudad, hobby);
                Console.WriteLine("Persona agregada/actualizada.");
                break;
            }
            case "2":
            {
                var personas = await neo.ListPeopleAsync();
                if (personas.Count == 0)
                {
                    Console.WriteLine("No hay personas registradas.");
                }
                else
                {
                    foreach (var p in personas)
                        Console.WriteLine($"- {p.Nombre} | Ciudad: {p.Ciudad} | Hobby: {p.Hobby}");
                }
                break;
            }
            case "3":
            {
                var nombre = ReadNonEmpty("Nombre a buscar: ");
                var p = await neo.FindPersonAsync(nombre);
                if (p is null) Console.WriteLine("No encontrada.");
                else Console.WriteLine($"{p.Nombre} | Ciudad: {p.Ciudad} | Hobby: {p.Hobby}");
                Console.Write("¿Deseas eliminar esta persona? (s/N): ");
                var resp = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
                if (resp == "s" || resp == "si" || resp == "sí")
                {
                    var ok = await neo.DeletePersonAsync(nombre);
                    Console.WriteLine(ok ? "Eliminada." : "No se pudo eliminar.");
                }
                break;
            }
            case "4":
            {
                var a = ReadNonEmpty("Nombre A: ");
                var b = ReadNonEmpty("Nombre B: ");
                var ok = await neo.CreateFriendshipAsync(a, b);
                Console.WriteLine(ok ? "Amistad creada (simétrica)." : "No se pudo crear (¿mismo nombre o inexistentes?).");
                break;
            }
            case "5":
            {
                var nombre = ReadNonEmpty("Nombre: ");
                var amigos = await neo.ListFriendsAsync(nombre);
                if (amigos.Count == 0) Console.WriteLine("Sin amigos registrados.");
                else foreach (var n in amigos) Console.WriteLine("- " + n);
                break;
            }
            case "6":
            {
                var a = ReadNonEmpty("Nombre A: ");
                var b = ReadNonEmpty("Nombre B: ");
                var n = await neo.DeleteFriendshipAsync(a, b);
                Console.WriteLine($"Relaciones eliminadas: {n}");
                break;
            }
            case "7":
            {
                var nombre = ReadNonEmpty("Nombre: ");
                var recs = await neo.RecommendByCityAsync(nombre);
                if (recs.Count == 0) Console.WriteLine("Sin recomendaciones por ciudad.");
                else foreach (var n in recs) Console.WriteLine("- " + n);
                break;
            }
            case "8":
            {
                var nombre = ReadNonEmpty("Nombre: ");
                var recs = await neo.RecommendByHobbyAsync(nombre);
                if (recs.Count == 0) Console.WriteLine("Sin recomendaciones por hobby.");
                else foreach (var n in recs) Console.WriteLine("- " + n);
                break;
            }
            case "9":
            {
                var (totalPersonas, totalAmistades) = await neo.GetStatsAsync();
                Console.WriteLine($"Total de personas: {totalPersonas}");
                Console.WriteLine($"Total de amistades: {totalAmistades}");
                break;
            }
            case "0":
                Console.WriteLine("¡Hasta luego!");
                return;
            default:
                Console.WriteLine("Opción no válida.");
                break;
        }
    }
    catch (ClientException cex)
    {
        Console.WriteLine("Error de consulta: " + cex.Message);
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error: " + ex.Message);
    }
}
