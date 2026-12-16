# MCP-RVT-DJ · MCP Revit de consulta y modelado

Servidor **MCP (Model Context Protocol)** de **Digital Jump** que vive dentro de Autodesk Revit (**2021 a 2027**) y deja que una IA compatible con MCP (Claude, Gemini, Cursor, VS Code, Codex…) **consulte** un modelo y **cree elementos** uno a uno: muros, columnas, vigas, losas, puertas, tuberías y más.

> Tecnología aplicada a infraestructura y construcción.

- **Solo crea, no destruye.** Ninguna herramienta borra ni modifica elementos existentes, ni guarda el archivo. Cada creación es una transacción propia que se deshace con Ctrl+Z.
- **Contador de tokens.** La ventana de estado muestra cuánto envían y devuelven las herramientas.
- **Sin cuenta.** No hay inicio de sesión ni registro: instala, abre Revit y conecta.
- **Local.** El servidor escucha solo en `127.0.0.1:5003`. Nada sale de tu computadora.

```
Claude / Gemini / Cursor / VS Code ──stdio──▶ DjRevitMcpBridge.exe ──HTTP local──▶ Add-in (servidor MCP :5003) ──▶ API de Revit
```

## Herramientas (29)

| Grupo | Herramientas |
|---|---|
| Proyecto | `ping`, `get_project_info`, `get_model_statistics`, `get_categories`, `get_levels` |
| Vistas y planos | `get_views`, `get_sheets` |
| Elementos | `get_elements_by_category`, `get_element_properties` |
| Familias | `get_families` |
| Espacios y cantidades | `get_rooms`, `get_material_quantities` |
| Coordinación | `detect_clashes` |
| Tipos disponibles | `get_system_types`, `get_mep_types` |
| Modelado: referencias | `create_level`, `create_grid` |
| Modelado: arquitectura | `create_wall`, `create_floor`, `create_roof`, `create_door`, `create_window`, `create_room`, `place_family_instance` |
| Modelado: estructura | `create_column`, `create_beam`, `create_foundation` |
| Modelado: instalaciones | `create_pipe`, `create_duct` |

Las longitudes van en metros (diámetros y secciones MEP en milímetros). Las familias de columnas, vigas, zapatas, puertas y ventanas deben estar cargadas en el proyecto.

## Contador de tokens

En **Estado MCP** se ve el total de la sesión, las llamadas y las herramientas que más consumen. Es una **estimación** (4 caracteres ≈ 1 token) de los argumentos y respuestas de las herramientas. No incluye la conversación, el razonamiento de la IA ni la facturación de tu cliente.

La lista está cerrada en `PublicTools` ([`plugin/Core/ToolBase.cs`](plugin/Core/ToolBase.cs)): una herramienta nueva nace oculta hasta que se añade ahí a propósito.

## Gestionar herramientas y ahorrar contexto

Cada herramienta publicada ocupa contexto en tu IA, aunque no la use. En **Digital Jump ▸ Herramientas** eliges qué ve:

- **Selección por especialidad.** Marca las que quieras o usa Consulta, Arquitectura, Estructura o MEP. Lo desactivado no se publica ni se puede ejecutar.
- **Modo ahorro.** La IA ve solo `buscar_herramientas` y `usar_herramienta`, y pide la definición de cada herramienta cuando la necesita.

| Selección | Definiciones (estimado) |
|---|---|
| Todas (29) | ≈ 4 600 tokens |
| Arquitectura | ≈ 3 300 |
| Estructura o MEP | ≈ 2 800 |
| Solo consulta | ≈ 1 600 |
| Modo ahorro | ≈ 370, más cada definición consultada |

El modo ahorro añade una llamada de búsqueda, y el permiso que pide tu cliente es para `usar_herramienta`, no para cada herramienta. Algunos clientes ya cargan las definiciones bajo demanda; en ellos el ahorro es menor. La selección se guarda en `%LOCALAPPDATA%\DigitalJump-RevitMCP\tools.json`.

## Instalación

1. Descarga el instalador de tu versión de Revit (**2021 a 2027**) desde [**Releases**](../../releases/latest): `DjRevitMcp_<año>_Setup.exe`.
2. Cierra Revit y tu cliente de IA, ejecuta el instalador (registra el servidor `digital-jump-revit` en los clientes MCP que detecte) y abre Revit con un proyecto.
3. En Revit aparece la pestaña **Digital Jump ▸ MCP Revit**, con los botones **Estado MCP** y **Herramientas**.
4. Reinicia tu cliente de IA y pregunta, por ejemplo: *«Dame el resumen del proyecto»*.

Guía por cliente: [`docs/CLIENTES.md`](docs/CLIENTES.md).

## Compilar

Requiere .NET SDK. La API de Revit se toma de la instalación local o, si no existe, de NuGet.

```powershell
dotnet build plugin/DjRevitMcp.csproj -c Release "-p:RevitVersion=2025"   # 2021 … 2027
dotnet build bridge/DjRevitMcpBridge.csproj -c Release -o bridge/build-output
```

`plugin/empaquetar.bat <año>` genera además el instalador en `installer/` (requiere Inno Setup 6).

## Seguridad

El servidor solo acepta conexiones locales y exige un token aleatorio que genera el add-in en `%LOCALAPPDATA%\DigitalJump-RevitMCP\token.txt`. El puente lo lee solo; sirve para que una página web abierta en tu navegador no pueda consultar ni modificar el modelo. No es una cuenta ni un inicio de sesión.

## Estructura

- `plugin/` · add-in de Revit (C#): servidor MCP, herramientas de consulta y modelado, y ventana de estado con la marca Digital Jump.
- `bridge/` · puente stdio ⇄ HTTP y registro automático en clientes MCP.
- `docs/` · conexión por cliente.

---

Digital Jump · [digitaljump.lat](https://digitaljump.lat)
