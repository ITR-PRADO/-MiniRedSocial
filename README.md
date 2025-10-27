Mini Red Social (Neo4j)

Requisitos
- .NET SDK 9.0
- Docker (para Neo4j)

Arranque de Neo4j (Docker)
- Contenedor: `neo4j:5`
- Puertos: 7474 (HTTP), 7687 (Bolt)

Comando sugerido:
```
docker run --name neo4j-social -p 7474:7474 -p 7687:7687 -d \
  -e NEO4J_AUTH=neo4j/password123 \
  neo4j:5
```

Configuración (variables de entorno opcionales)
- `NEO4J_URI` (por defecto `bolt://localhost:7687`)
- `NEO4J_USER` (por defecto `neo4j`)
- `NEO4J_PASSWORD` (por defecto `password123`)

Ejecución
```
dotnet run --project MiniRedSocial
```

Modelo de datos
- Nodo `:Persona` con propiedades: `nombre` (único), `ciudad`, `hobby`.
- Relación simétrica `:AMIGO_DE` (se crean dos direcciones y se consultan de forma no dirigida).

Menú
1. Agregar persona
2. Listar todas las personas
3. Buscar persona (con opción de eliminarla)
4. Crear amistad
5. Ver amigos de una persona
6. Eliminar amistad
7. Recomendaciones por ciudad
8. Recomendaciones por hobby
9. Estadísticas (personas y amistades únicas)
0. Salir

Notas técnicas
- Al iniciar crea una restricción de unicidad: `(:Persona).nombre`.
- Todas las consultas usan parámetros (Neo4j.Driver 5.x).

## Análisis del Modelo

### ¿Por qué utilizar Neo4j para una red social?

Elegir una base de datos de grafos como Neo4j para modelar una red social ofrece ventajas significativas sobre las bases de datos relacionales tradicionales. La razón principal es que los grafos están diseñados para gestionar datos interconectados de manera nativa.

1.  **Las relaciones son el foco principal:** En un grafo, las relaciones (como `:AMIGO_DE`) son entidades de primera clase. Esto permite realizar consultas complejas, como "amigos de mis amigos" o "personas que no son mis amigos pero viven en mi misma ciudad", de una forma mucho más natural e intuitiva usando el lenguaje Cypher. Por ejemplo, un patrón como `(usuario)-[:AMIGO_DE]-(amigo)-[:AMIGO_DE]-(amigo_de_amigo)` es increíblemente expresivo.

2.  **Rendimiento superior en consultas de red:** A medida que la red social crece, las consultas que atraviesan relaciones (recorridos) se vuelven muy lentas y costosas en bases de datos relacionales, ya que requieren múltiples operaciones de `JOIN`. En Neo4j, estas operaciones son extremadamente rápidas porque en lugar de calcular las relaciones en tiempo de consulta, simplemente las recorre.

3.  **Flexibilidad para evolucionar:** El modelo de grafos es muy flexible. Si en el futuro quisiéramos añadir nuevas características, como "grupos", "eventos" o más atributos a las personas (por ejemplo, `trabajo` o `estudios`), podríamos hacerlo sin necesidad de realizar migraciones de esquema complejas y costosas.

### Desafíos de Escalabilidad y Rendimiento

Aunque Neo4j es potente, una red social a gran escala presenta desafíos únicos:

*   **Nodos "celebridad" (Supernodos):** Personas con millones de amigos pueden ralentizar las consultas si no se gestionan adecuadamente.
*   **Escrituras intensivas:** La creación constante de nuevas amistades puede generar "puntos calientes" de escritura.
*   **Recomendaciones en tiempo real:** Calcular sugerencias de amigos para millones de usuarios de forma instantánea es computacionalmente intensivo.

Para mitigar estos desafíos, se pueden aplicar varias optimizaciones:

*   **Uso de Índices:** Crear índices sobre propiedades clave como `nombre`, `ciudad` o `hobby` acelera drásticamente las búsquedas y los filtros.
*   **Optimización de Consultas (Cypher):** Escribir consultas eficientes es crucial. Por ejemplo, al contar amistades, es importante evitar el doble conteo de relaciones simétricas usando una condición como `id(a) < id(b)`.
*   **Gestión de Conexiones:** Utilizar un pool de conexiones y asegurar que las sesiones de base de datos se usen y se cierren eficientemente es fundamental para el rendimiento.
*   **Cálculos Offline y Caché:** Para recomendaciones muy complejas o análisis de red, se pueden pre-calcular los resultados y almacenarlos en caché o en propiedades del grafo. Para tareas aún más avanzadas, herramientas como la Graph Data Science (GDS) Library de Neo4j permiten ejecutar algoritmos de grafos de forma optimizada.

