# GMapper

A lightweight, reflection-based mapper service for ASP.NET Core. Define your mappings explicitly — no convention magic, no configuration files.

---

### Registration

```csharp
builder.Services.AddGMapper();
```

Mappers are discovered automatically by scanning assemblies for implementations of `IMapper<TSource, TDestination>`.

To include mappers from additional assemblies:

```csharp
builder.Services.AddGMapper(typeof(SomeOtherProject.SomeClass).Assembly);
```

---

### Defining a Mapper

Implement `IMapper<TSource, TDestination>`:

```csharp
public class PlayerMapper : IMapper<Player, PlayerDto>
{
    public PlayerDto Map(Player source) => new()
    {
        Id   = source.Id,
        Name = source.Name
    };
}
```

No registration needed — mappers are discovered and registered automatically at startup.

---

### Usage

- Note: Examples using Generic Repository pattern for data access, but you can use any data access approach.

Inject `IMapperService` wherever you need it:

```csharp
public class EntityService
{
    private readonly IMapperService _mapper;

    public EntityService(IMapperService mapper) => _mapper = mapper;
    public async Task<EntityDto> GetAsync(int id, CancellationToken ct)
    {
        var entity = await _unitOfWork.GetRepository<Entity>().GetByIdAsync(id, ct);
        
        if (entity == null)
            throw new KeyNotFoundException($"Entity {id} not found");

        return _mapper.Map<Entity, EntityDto>(entity);
    }
}
```

---

### Mapping a Collection

```csharp
var players = await _unitOfWork.GetRepository<Entity>()
    .GetAsync(filter: p => p.IsActive, ct: ct);

var dtos = _mapper.MapCollection<Entity, EntityDto>(entities);
```

---

### API

| Method | Description |
|---|---|
| `Map<TSource, TDestination>(source)` | Maps a single object |
| `MapCollection<TSource, TDestination>(source)` | Maps a collection of objects |
| `TryMap<TSource, TDestination>(source, out result)` | Maps without throwing if no mapper is registered |

---

### Notes

- Null checking is the responsibility of the caller — `Map` assumes a valid non-null source
- If no mapper is registered for a type pair, `Map` throws `InvalidOperationException`
- Use `TryMap` when you are unsure whether a mapper exists for a given type pair