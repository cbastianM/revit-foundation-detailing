# FoundationDetail

Add-in de Revit (C#) que lee el JSON exportado por **CimentApp** (`FoundationAPP_Revit.json`, esquema `foundationapp.revit` 2.0) y genera:

- una **familia de cimentación** por cada familia del JSON, a partir de la familia de biblioteca de Revit `M_Footing-Rectangular.rfa`;
- un **tipo** por cada tipo del JSON (dimensiones B × L × espesor);
- las **instancias** en planta, con su posición, nivel y cota de base;
- los **datos geotécnicos** como parámetros de tipo o de ejemplar, ordenados por sección.

## Estructura

```
FoundationDetail.sln
src/
  FoundationDetail.Core/     Lectura, validación y plan del JSON (sin Revit; testeable)
  FoundationDetail.Cli/      Modo prueba: valida un JSON y muestra lo que se generaría
  FoundationDetail.Revit/    Add-in: comando, familias, tipos, colocación
families/
  M_Footing-Rectangular.rfa  Familia base (copia de la biblioteca de Revit 2026, sin cambios)
scripts/
  Install-FoundationDetail.ps1
```

## Requisitos

- Revit 2026 instalado (ruta por defecto `C:\Program Files\Autodesk\Revit 2026`).
- .NET SDK 10 (en este equipo: 10.0.401).

## Probar el JSON sin abrir Revit

```powershell
dotnet run --project .\src\FoundationDetail.Cli -- "C:\Users\<you>\Downloads\FoundationAPP_Revit.json"
```

Muestra los errores y avisos de validación, las familias, los tipos, las instancias y los valores de cada parámetro. Devuelve código 2 si el JSON tiene errores.

## Instalar el add-in

Cierra Revit antes de instalar: Windows no permite reemplazar la DLL mientras Revit la tiene cargada.

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Install-FoundationDetail.ps1
```

Compila en Release y copia el add-in a `%APPDATA%\Autodesk\Revit\Addins\2026\`. Para otra versión: `-RevitYear 2027`.

## Usar el add-in

1. Abre un **proyecto** en Revit (no una familia).
2. Pestaña **Complementos** → grupo de herramientas externas → **Importar JSON de cimentaciones**. Ya no hay pestaña propia.
3. Elige el JSON. Se muestra un resumen con las familias, tipos e instancias y los avisos de validación y auditoría. Si el proyecto ya tiene zapatas importadas, elige entre **Reemplazar**, **Añadir** o **Cancelar**. Solo se acepta la versión 2.0 del esquema.
4. Las familias generadas se guardan en `Documentos\FoundationDetail\Families\*.rfa`.

## Formato del JSON que lee el add-in

El add-in lee el JSON exportado por CimentApp con el esquema `foundationapp.revit`, versión `2.0`. Si falta un campo obligatorio o un valor no es válido, la importación se detiene y el diálogo indica qué falla.

| Campo | Obligatorio | Qué debe contener |
|---|---|---|
| `schema.name` | sí | `foundationapp.revit` |
| `schema.version` | sí | `2.0` |
| `units.length`, `units.force`, `units.stress` | sí | `m`, `kN` y `kPa` |
| `levels[].name`, `levels[].elevation_m` | recomendado | Cada `placement.level` debe existir aquí. Si no, se crea con cota 0 y aparece un aviso. |
| `analysis.FS`, `analysis.footing_type`, `analysis.bearing_method`, `analysis.analysis_mode` | no | Se copian a los parámetros de tipo |
| `families[].key` | sí | Identificador único. Las instancias lo usan en `family`. |
| `families[].family_name_hint` | recomendado | Nombre de la familia en Revit. Si falta, se usa `key`. |
| `families[].types[].name` | sí | Único dentro de la familia. Las instancias lo usan en `type`. |
| `families[].types[].parameters.width_B_m`, `length_L_m`, `thickness_m` | sí | Números mayores que cero |
| `families[].types[].instance_ids` | recomendado | Las instancias de ese tipo. Si no coincide, aparece un aviso. |
| `instances[].id` | sí | Único |
| `instances[].name` | no | Marca en Revit. Si falta, se usa `id`. |
| `instances[].family`, `instances[].type` | sí | Deben existir en `families` |
| `instances[].placement.x_m`, `y_m` | sí | Centro de la zapata en planta |
| `instances[].placement.level` | sí | Nombre de un nivel |
| `instances[].placement.base_elevation_m` o `offset_m` | una de las dos | Cota de la base. Si están las dos, se usa `base_elevation_m`. |
| `instances[].placement.rotation_deg` | no | Por defecto, 0 |
| `instances[].instance_parameters` | no | `Df_m`, `Df_source`, `P_service_kN`, `self_weight_kN`, `soil_over_footing_kN`, `total_load_kN`. Los que falten quedan vacíos. |
| `instances[].analysis.bearing` | no | `qa_kPa`, `q_applied_kPa`, `utilization`, `status`, y los bloques `meyerhof` y `terzaghi` |
| `instances[].analysis.settlement` | no | `elastic_mm`, `consolidation_mm`, `total_mm`, `z_inf_m`, `total_status`. Puede ser `null`. |
| `instances[].geotechnical.soil_at_base` | no | `name`, `soil_type`, `gamma_kN_m3`, `phi_used_deg`, `c_used_kPa` |
| `instances[].geotechnical.stress_at_base.sigma_v_total_kPa` | no | Tensión vertical en la base |
| `audit`, `instances[].audit` | no | Avisos que se muestran antes de importar |
| `project.input_fingerprint` | no | Se guarda en cada zapata para detectar si el JSON cambió |

Los demás campos del JSON (estratos, apoyos, rejilla, diferenciales, nivel freático) se ignoran.

**Bloquean la importación (error):** esquema o unidades distintos de los indicados; familias o instancias vacías; familia sin `key`; tipo sin `name` o repetido; dimensiones que faltan o no son mayores que cero; instancia sin `id`, con `id` repetido, con familia o tipo inexistente, sin `placement`, sin `level` o sin cota; JSON mal formado.

**No bloquean (aviso):** nivel que no está en `levels`; `instance_ids` que no coinciden; capacidad, asentamiento o auditoría con estado distinto de `ok`; falta `qa_kPa`; falta `family_name_hint`. Los avisos de auditoría de CimentApp se muestran en el diálogo, y los de tipo `error` tampoco bloquean.

### Ejemplo mínimo

Este JSON pasa la validación sin errores ni avisos (comprobado con el CLI):

```json
{
  "schema": { "name": "foundationapp.revit", "version": "2.0" },
  "units": { "length": "m", "force": "kN", "stress": "kPa" },
  "levels": [ { "name": "Ground", "elevation_m": 0.0 } ],
  "analysis": {
    "FS": 3.0,
    "footing_type": "Zapata aislada cuadrada",
    "bearing_method": "Meyerhof",
    "analysis_mode": "drained"
  },
  "families": [
    {
      "key": "isolated_footing",
      "revit_category": "Structural Foundations",
      "family_name_hint": "Isolated Foundation (rectangular)",
      "types": [
        {
          "name": "1800x1800x500 mm",
          "parameters": { "width_B_m": 1.8, "length_L_m": 1.8, "thickness_m": 0.5, "shape": "square" },
          "instance_ids": [ "A1" ]
        }
      ]
    }
  ],
  "instances": [
    {
      "id": "A1",
      "name": "A1",
      "family": "isolated_footing",
      "type": "1800x1800x500 mm",
      "placement": {
        "x_m": 0.0,
        "y_m": 0.0,
        "rotation_deg": 0.0,
        "level": "Ground",
        "offset_m": -1.5,
        "base_elevation_m": -1.5
      },
      "instance_parameters": {
        "Df_m": 1.5,
        "Df_source": "global",
        "P_service_kN": 800.0,
        "total_load_kN": 897.2
      },
      "analysis": {
        "bearing": {
          "qa_kPa": 396.65,
          "q_applied_kPa": 276.91,
          "utilization": 0.6981,
          "status": "ok"
        }
      },
      "audit": { "status": "ok", "issues": [] }
    }
  ],
  "audit": { "status": "ok", "issues": [] }
}
```

Para comprobar cualquier JSON antes de importarlo en Revit:

```powershell
dotnet run --project .\src\FoundationDetail.Cli -- "ruta\al\archivo.json"
```

## Correspondencia JSON → Revit

| JSON | Revit |
|---|---|
| `families[].family_name_hint` | Nombre de la familia (`Isolated Foundation (rectangular).rfa`) |
| `types[].name` | Tipo (`1800x1800x500 mm`) |
| `types[].parameters.width_B_m` / `length_L_m` / `thickness_m` | Parámetros de tipo `Width`, `Length`, `Foundation Thickness` |
| `instances[].name` | Marca (`Mark`) |
| `instances[].placement.x_m`, `y_m` | Centro de la zapata en planta |
| `instances[].placement.base_elevation_m` | Cota inferior de la zapata |
| `instances[].placement.level` | Nivel (si no existe, se crea con la cota del JSON) |
| `instances[].placement.rotation_deg` | Giro alrededor de Z |
| `schema.version` | Solo se acepta `2.0`; otra versión se rechaza |
| `project.input_fingerprint` | Parámetro `07 Check Source Fingerprint` de cada zapata |
| `audit.issues[]` e `instances[].audit.issues[]` | Avisos en el diálogo antes de importar (los `error` de auditoría no bloquean la importación) |

Las unidades del JSON (m, kN, kPa) se convierten a las internas de Revit. El add-in solo acepta esas unidades; si el JSON trae otras, se rechaza con un error.

## Parámetros

Los nombres van en inglés y llevan un número delante. Cuando existe, el símbolo va entre paréntesis al final. Revit muestra los parámetros ordenados por nombre y la API no permite fijar otro orden, así que el número es lo que define la secuencia: primero los datos de entrada (`01` cimentación, `02` cargas), luego la capacidad de carga (`03`), el detalle de Meyerhof (`04`) y de Terzaghi (`05`), los asentamientos (`06`) y, al final, las verificaciones (`07`).

Los símbolos de asentamientos (Se, Sc, St) son los habituales en geotecnia; el JSON no los trae con nombre propio.

**Tipo** (Propiedades de tipo):

| Parámetro | Unidad | Origen en el JSON |
|---|---|---|
| `01 Soil Name` | texto | `geotechnical.soil_at_base.name` |
| `01 Soil Type` | texto | `geotechnical.soil_at_base.soil_type` |
| `01 Soil Unit Weight (γ)` | kN/m³ | `soil_at_base.gamma_kN_m3` |
| `01 Soil Friction Angle (φ)` | ° | `soil_at_base.phi_used_deg` |
| `01 Soil Cohesion (c)` | kPa | `soil_at_base.c_used_kPa` |
| `02 Analysis Footing Type` | texto | `analysis.footing_type` |
| `02 Analysis Method` | texto | `bearing.method` |
| `02 Analysis Mode` | texto | `bearing.analysis_mode` |
| `02 Analysis Safety Factor (FS)` | — | `analysis.FS` |

**Ejemplar** (cada zapata):

| Parámetro | Unidad | Origen en el JSON |
|---|---|---|
| `01 Foundation Depth (Df)` | m | `instance_parameters.Df_m` |
| `01 Foundation Depth Source` | texto | `instance_parameters.Df_source` |
| `02 Service Load (P)` | kN | `P_service_kN` |
| `02 Foundation Self Weight` | kN | `self_weight_kN` |
| `02 Soil Weight Over Foundation` | kN | `soil_over_footing_kN` |
| `02 Total Load` | kN | `total_load_kN` |
| `03 Allowable Bearing Capacity (qa)` | kPa | `bearing.qa_kPa` |
| `03 Applied Pressure (q_app)` | kPa | `bearing.q_applied_kPa` |
| `03 Utilization` | — | `bearing.utilization` |
| `03 Vertical Stress At Base (σv)` | kPa | `stress_at_base.sigma_v_total_kPa` |
| `03 Surcharge At Base (q)` | kPa | `q_sobrecar` (del método usado) |
| `03 Unit Weight At Base (γ')` | kN/m³ | `gamma_bar` (del método usado) |
| `03 Groundwater Case` | — | `wt_case` (del método usado) |
| `03 Groundwater Condition` | texto | `wt_desc` (del método usado) |
| `04 Meyerhof Ultimate Bearing Capacity (qu)` | kPa | `bearing.meyerhof.qu` |
| `04 Meyerhof Net Bearing Capacity (qnet)` | kPa | `bearing.meyerhof.qnet` |
| `04 Meyerhof Allowable Bearing Capacity (qa)` | kPa | `bearing.meyerhof.qa` |
| `04 Meyerhof Cohesion Bearing Factor (Nc)` | — | `bearing.meyerhof.Nc` |
| `04 Meyerhof Surcharge Bearing Factor (Nq)` | — | `bearing.meyerhof.Nq` |
| `04 Meyerhof Unit Weight Bearing Factor (Nγ)` | — | `bearing.meyerhof.Ng` |
| `04 Meyerhof Cohesion Shape Factor (Fcs)` | — | `Fcs` |
| `04 Meyerhof Surcharge Shape Factor (Fqs)` | — | `Fqs` |
| `04 Meyerhof Unit Weight Shape Factor (Fγs)` | — | `Fgs` |
| `04 Meyerhof Cohesion Depth Factor (Fcd)` | — | `Fcd` |
| `04 Meyerhof Surcharge Depth Factor (Fqd)` | — | `Fqd` |
| `04 Meyerhof Unit Weight Depth Factor (Fγd)` | — | `Fgd` |
| `04 Meyerhof Cohesion Inclination Factor (Fci)` | — | `Fci` |
| `04 Meyerhof Surcharge Inclination Factor (Fqi)` | — | `Fqi` |
| `04 Meyerhof Unit Weight Inclination Factor (Fγi)` | — | `Fgi` |
| `04 Meyerhof Load Inclination Angle (β)` | ° | `bearing.meyerhof.beta_deg` |
| `05 Terzaghi Ultimate Bearing Capacity (qu)` | kPa | `bearing.terzaghi.qu` |
| `05 Terzaghi Net Bearing Capacity (qnet)` | kPa | `bearing.terzaghi.qnet` |
| `05 Terzaghi Allowable Bearing Capacity (qa)` | kPa | `bearing.terzaghi.qa` |
| `05 Terzaghi Cohesion Bearing Factor (Nc)` | — | `bearing.terzaghi.Nc` |
| `05 Terzaghi Surcharge Bearing Factor (Nq)` | — | `bearing.terzaghi.Nq` |
| `05 Terzaghi Unit Weight Bearing Factor (Nγ)` | — | `bearing.terzaghi.Ng` |
| `05 Terzaghi Cohesion Shape Factor (sc)` | — | `sc` |
| `05 Terzaghi Surcharge Shape Factor (sq)` | — | `sq` |
| `05 Terzaghi Unit Weight Shape Factor (sγ)` | — | `sg` |
| `06 Elastic Settlement (Se)` | mm | `settlement.elastic_mm` |
| `06 Consolidation Settlement (Sc)` | mm | `settlement.consolidation_mm` (vacío si no se calculó) |
| `06 Influence Depth (z_inf)` | m | `settlement.z_inf_m` |
| `06 Total Settlement (St)` | mm | `settlement.total_mm` |
| `07 Check Audit` | texto | `audit.status` |
| `07 Check Capacity` | texto | `bearing.status` |
| `07 Check Settlement` | texto | `settlement.total_status` |
| `07 Check Source Fingerprint` | texto | `project.input_fingerprint` (huella del JSON importado) |

Los parámetros son de familia: aparecen en propiedades y en planificaciones de la categoría *Cimentaciones estructurales*. Los valores de texto (como `Arena` o `Zapata aislada cuadrada`) se toman tal cual del JSON.

## Configuración

`FoundationDetail.settings.json` (junto a la DLL instalada):

```json
{
  "baseFamilyPath": "Families/M_Footing-Rectangular.rfa",
  "outputFolder": null,
  "parameterNames": {
    "Width": [ "Width", "Ancho" ],
    "Length": [ "Length", "Largo" ],
    "Thickness": [ "Foundation Thickness", "Foundation_Thickness", "Thickness", "Espesor" ]
  }
}
```

- `baseFamilyPath`: familia base. Por defecto, la copia de `families/` que se instala junto a la DLL (`Families/M_Footing-Rectangular.rfa`). Puede ser una ruta relativa a la carpeta del add-in o absoluta, por ejemplo a tu propia familia de zapata. Vacío = busca `M_Footing-Rectangular.rfa` en la biblioteca de Revit.
- `outputFolder`: carpeta de las familias generadas. Vacío = `Documentos\FoundationDetail\Families`.
- `parameterNames`: nombres de los parámetros de dimensión de tu familia base. Si la familia usa otros nombres, el add-in lo indica en el error y lista los parámetros disponibles.

## Limitaciones y cosas a comprobar en Revit

El add-in **no dibuja la geometría desde cero**: parte de una familia paramétrica de Revit y le añade los parámetros y los tipos. Eso garantiza una geometría válida, pero depende de la familia base.

1. **Orientación**: el JSON define B en X y L en Y. El add-in asigna B a `Width` y L a `Length` con giro 0. Si `Width` de la familia base va en Y, las zapatas rectangulares saldrán giradas 90°. Los cuadrados no se ven afectados.
2. **Sentido del giro**: `rotation_deg` se aplica con la regla de la mano derecha alrededor de Z (positivo = antihorario en planta). Confirma que coincide con el giro que usa CimentApp si usas giros.
3. **Cota**: la zapata se alinea con su caja envolvente, así que la cota inferior queda en `base_elevation_m` aunque el origen de la familia esté arriba o abajo.
4. **Zapatas de importaciones anteriores**: si el proyecto ya tiene zapatas del add-in, el diálogo lo indica y ofrece **Reemplazar** (borra esas zapatas y coloca las nuevas) o **Añadir** (las deja y duplica). La huella `07 Check Source Fingerprint` dice si coinciden con el JSON actual o vienen de otra versión.
5. Las familias se regeneran en cada importación. Los parámetros de una familia anterior se pierden al sobrescribirla, así que las zapatas antiguas conviene reemplazarlas en lugar de añadirlas.
6. No se guardan como parámetros el listado de estratos, los apoyos, la rejilla, los diferenciales ni el nivel freático. Los avisos de auditoría se muestran en el diálogo antes de importar, pero no se guardan uno a uno.
7. Los símbolos con γ, φ, σ y β son caracteres Unicode en el nombre del parámetro. No se ha probado todavía que Revit los acepte en todas las configuraciones.

## Estado de la verificación

- Núcleo (`FoundationDetail.Core`): probado con `FoundationAPP_Revit.json`. Sin errores ni avisos. Probado también con un JSON con unidades incorrectas, un tipo inexistente, un nivel sin nombre y JSON mal formado: detecta cada caso.
- Add-in (`FoundationDetail.Revit`): compila en Release contra `RevitAPI.dll` de Revit 2026 sin errores ni advertencias.
- Compilado y probado con el CLI: versión 2.1 rechazada; avisos de auditoría mostrados.
- En Revit (proyecto de prueba, versión anterior de los nombres): la pestaña aparece, la importación carga la familia y coloca 4 zapatas, y los parámetros de tipo e instancia muestran los valores del JSON.
- Pendiente en Revit: los nombres nuevos con símbolos, el diálogo de Reemplazar/Añadir y el borrado de zapatas anteriores; la cota de la base en un alzado; la orientación con una familia no cuadrada.
