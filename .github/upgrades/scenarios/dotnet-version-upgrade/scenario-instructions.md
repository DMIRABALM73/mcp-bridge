# .NET Version Upgrade

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: net11.0
- **Scope**: src/dotnet/vendor/Noise/Noise.csproj only

## Upgrade Options
- **Upgrade Strategy**: Top-Down

## Strategy
**Selected**: Top-Down (Application-First)
**Rationale**: User-selected incremental strategy for a project-scoped modernization; because only one class-library project is in scope, the plan uses a simplified single-project task.

### Execution Constraints
- Modernize only src/dotnet/vendor/Noise/Noise.csproj and directly relevant validation.
- Treat the project as the remaining project because no application or multi-targeting consumers are in the assessment scope.
- Retarget, restore, build, and test in a bounded pass.
- Preserve unrelated stashed changes and do not restore or incorporate them unless directly required.

## Source Control
- **Source Branch**: development
- **Working Branch**: upgrade-dotnet-11
- **Pending Changes**: Stashed before branch creation
- **Commit Strategy**: After Each Task
- **Branch Sync**: Disabled
