# Reglas de Codificación y Arquitectura del Proyecto (AGENTS)

Este archivo define las reglas de comportamiento y desarrollo para los asistentes de IA que interactúen con este repositorio.

## 1. Directrices de Arquitectura
Este proyecto sigue una **Clean Architecture (Arquitectura Limpia) simplificada en un solo proyecto (`Api`)** combinada con **CQRS y Vertical Slices**.

- **Dominio (`Domain/`)**:
  - No puede importar namespaces de `Application`, `Infrastructure`, `Controllers` o librerías externas de persistencia/red.
  - Las entidades deben proteger su estado interno usando encapsulación (por ejemplo, `private set` en propiedades, métodos para mutar estado).
  - Define aquí los objetos de valor (`ValueObjects`) y entidades base.
  
- **Aplicación (`Application/`)**:
  - Organizada en **Vertical Slices (Rebanadas Verticales)** en la carpeta `Application/Features/`.
  - Cada slice debe residir en **un solo archivo** (por ejemplo, `Application/Features/Usuarios/CrearUsuario.cs`) y agrupar todo lo necesario: el comando/consulta (`Command`/`Query`), el manejador (`CommandHandler`/`QueryHandler`), el validador de FluentValidation y el DTO de respuesta.
  - La comunicación se maneja vía **MediatR**.
  - Los casos de uso (handlers) consumen directamente `ApplicationDbContext` para simplificar y acelerar el acceso a datos. Las interfaces en `Application/Abstractions/` quedan reservadas para otras integraciones externas.
  
- **Infraestructura (`Infrastructure/`)**:
  - Contiene la configuración de acceso a datos (`Infrastructure/Data/`) con EF Core.
  - Todo mapeo de entidades se realiza con `IEntityTypeConfiguration<T>` en clases separadas dentro de `Infrastructure/Data/Configurations/`.
  
- **Presentación (`Controllers/` o `Endpoints/`)**:
  - Los controladores o Minimal APIs son delgados. Solo reciben la solicitud HTTP, la envían mediante el `ISender` de MediatR y devuelven la respuesta HTTP adecuada. No contienen lógica de validación compleja ni lógica de negocio.

## 2. Tecnologías y Librerías Utilizadas
- **Framework**: .NET 10.0
- **Base de Datos**: SQL Server (orquestado vía .NET Aspire) con Entity Framework Core.
- **Mensajería interna**: MediatR.
- **Validación**: FluentValidation.

## 3. Reglas Generales de C#
- Utilizar C# moderno (constructores primarios, expresiones de colección, tipos de registro, declaraciones `using` implícitas, nullable reference types habilitados).
- Mantener nombres claros en español para la lógica de dominio si la guía general o los modelos del usuario están en español, o mantener consistencia con los archivos existentes.
- Mantener los comentarios del código limpios y documentar la lógica de negocio no evidente.
