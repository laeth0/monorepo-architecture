# Vertical slice layout examples

Each row shows an example feature under `backend/src/Application/Features`. The real estate features are examples of file placement. Name the features after the target project's own business capabilities.

| Feature | Example contents |
| --- | --- |
| `Authentication` | `Login/` groups `LoginUseCase.cs`, `LoginRequest.cs`, `LoginResponse.cs`, `LoginValidator.cs`, and `LoginErrors.cs` for one operation. |
| `Buildings` | `Create/CreateBuildingUseCase.cs` implements creation. `SaveBuildingRequest.cs` and `SaveBuildingValidator.cs` sit at the feature root because create and update share them. |
| `Companies` | `Currencies/Get/` and `Currencies/Replace/` separate the two operations. `Currencies/CompanyCurrenciesResponse.cs` holds a contract shared within that subgroup. |
| `Currencies` | `CurrencyCatalog.cs` and `CurrencyDefinition.cs` group the reference data for this capability. |
| `Customers` | `List/` groups `ListCustomersUseCase.cs`, `ListCustomersQuery.cs`, `ListCustomersValidator.cs`, and `CustomerPage.cs`. `CustomerErrors.cs` sits at the feature root. |
| `Lands` | `Summary/` groups `GetLandSummaryUseCase.cs` and its `LandSummary.cs` response. |
| `LeasingContracts` | `Draft/SaveLeaseDraftUseCase.cs` and `Draft/SaveLeaseValidator.cs` handle drafts. `Lifecycle/` groups lifecycle operations. `LeaseErrors.cs` holds shared feature errors. |
| `PropertyImages` | `Upload/` contains `UploadPropertyImagesUseCase.cs` and `SavePropertyImages.cs`. `Read/` and `Delete/` own those operations. |
| `PropertyTransactions` | A named feature folder in the reference layout. Add operation slices as property transaction workflows are defined. |
| `Units` | `Create/`, `Delete/`, `Details/`, `List/`, and `Update/` contain the use cases. The complete layout appears below. |
| `Users` | `Permissions/Get/` and `Permissions/Replace/` own their operations. `Permissions/UserPermissionsResponse.cs` is shared within the subgroup. |

For a read and a write traced from controller to database, with the `Customers` tree and the use case and controller code, see [application patterns](application-patterns.md#follow-a-request-through-the-layers).

## Units feature layout

```text
backend/src/Application/Features/Units/
├── Create/
│   └── CreateUnitUseCase.cs
├── Delete/
│   └── DeleteUnitUseCase.cs
├── Details/
│   └── GetUnitUseCase.cs
├── List/
│   ├── ListUnitsQuery.cs
│   ├── ListUnitsUseCase.cs
│   ├── ListUnitsValidator.cs
│   └── UnitPage.cs
├── Update/
│   └── UpdateUnitUseCase.cs
├── SaveUnitRequest.cs
├── SaveUnitValidator.cs
├── UnitAssignments.cs
├── UnitBuilding.cs
├── UnitCustomerDetails.cs
├── UnitDetails.cs
├── UnitErrors.cs
├── UnitFields.cs
├── UnitReadQueries.cs
└── UnitSummary.cs
```

`SaveUnitRequest.cs` and `SaveUnitValidator.cs` serve create and update. `UnitAssignments.cs` handles shared assignment rules and changes. `UnitFields.cs` owns Unit field rules and normalization. `UnitReadQueries.cs` holds the shared details query. `UnitDetails.cs` combines `UnitSummary.cs` with owner and tenant data from `UnitCustomerDetails.cs`. `UnitSummary.cs` includes `UnitBuilding.cs`. `UnitErrors.cs` groups errors such as `Unit.NotFound` and `Unit.NumberAlreadyUsed` for reuse across slices.

## Unit endpoints and their slices

The Unit feature's HTTP endpoints are actions of `backend/src/Presentation/Controllers/UnitsController.cs`. The controller derives from `ApiController`. Each action delegates to its matching Application slice.

| HTTP endpoint | Application slice and feature contracts |
| --- | --- |
| `GET /api/units` | `List/ListUnitsUseCase.cs` takes `ListUnitsQuery` and returns `Result<UnitPage>`. |
| `GET /api/units/{id}` | `Details/GetUnitUseCase.cs` loads `UnitDetails` through `UnitReadQueries`. It returns `UnitErrors.NotFound` for a missing Unit and the controller maps the failure to HTTP Problem Details. |
| `POST /api/units` and `POST /api/units/with-images` | Both invoke `Create/CreateUnitUseCase.cs` with `SaveUnitRequest` and return `UnitDetails` on success. Presentation handles the multipart form for the image route. |
| `PUT /api/units/{id}` and `PUT /api/units/{id}/with-images` | Both invoke `Update/UpdateUnitUseCase.cs` with `SaveUnitRequest` and return `204 No Content` on success. |
| `DELETE /api/units/{id}` | `Delete/DeleteUnitUseCase.cs` performs the operation. The controller returns `204 No Content` on success. |

**Why.** The Application feature owns each Unit operation and the Unit-specific types it needs. Shared files have one home within `Units`, and the controller keeps the HTTP binding and response mapping in Presentation. Both JSON and multipart routes can therefore share the same business workflow.
