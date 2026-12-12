# Conventions

## CV-01 Code and tests

Use sealed record/readonly record struct snapshot types with immutable collections. Use Result or diagnostic collections for expected domain, validation, parse and I/O failures. Treat exceptions as programming faults or translate native/infrastructure exceptions at boundaries. Use operation IDs and localized UI feedback. Keep native objects at adapters and point geometry independent of DPI.

Build is deterministic with nullable enabled, warnings as errors and build-time style. Package pins come from [Directory.Packages.props](../../Directory.Packages.props), SDK from [global.json](../../global.json). CI is a Windows/macOS matrix with Unit, Integration, Desktop (headless) tests and framework-dependent publish smoke artifacts. A green headless suite does not establish real keyboard, device or platform behavior. [CI definition](../../.github/workflows/ci.yml)

## CV-02 Execution and evidence

Use repository rules and scope one stable task ID. Geometric JSON goldens compare contours, coordinates, hit targets and collision bounds. PNG comparisons tolerate documented antialias variation and complement geometry. Keep original tests and fixture semantics. Use planned test suites for future behaviors and name evidence still missing. A stage is verified only when its scenario and applicable manual checks pass.
