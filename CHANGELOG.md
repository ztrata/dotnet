# Changelog

## [0.1.0-preview.4](https://github.com/ztrata/dotnet/compare/v0.1.0-preview.3...v0.1.0-preview.4) (2026-12-28)


### Features

* add migrate:rollback and migrate:fresh commands for managing migrations ([#111](https://github.com/ztrata/dotnet/issues/111)) ([8e1f00d](https://github.com/ztrata/dotnet/commit/8e1f00db78b519794becfed023af6c900019dbaa))
* add Ztrata.Data.Migrations with ztrata migrate and migrate:status ([#108](https://github.com/ztrata/dotnet/issues/108)) ([e97bc2a](https://github.com/ztrata/dotnet/commit/e97bc2a5f7a0abd59b756a5f532fcf7bbfdfb41a))
* implement make:migration command for creating EF Core migrations ([#109](https://github.com/ztrata/dotnet/issues/109)) ([8b35c79](https://github.com/ztrata/dotnet/commit/8b35c79ffc93757fb12188e3cdd1f711f1b14e1a))
* let packages run ztrata commands inside the app ([#106](https://github.com/ztrata/dotnet/issues/106)) ([adc1d86](https://github.com/ztrata/dotnet/commit/adc1d8651612401a5da7ccb2227664f28f1d021b))
* let the queue use different drivers and run several jobs at once ([#103](https://github.com/ztrata/dotnet/issues/103)) ([6056ca5](https://github.com/ztrata/dotnet/commit/6056ca586297ce52a908f15f951907559d0997e3))
* Update routes and Inertia pages when dotnet watch applies changes ([#101](https://github.com/ztrata/dotnet/issues/101)) ([87a2237](https://github.com/ztrata/dotnet/commit/87a223796651873a173b11dc0dc00599bb5e68a1))

## [0.1.0-preview.3](https://github.com/ztrata/dotnet/compare/v0.1.0-preview.2...v0.1.0-preview.3) (2026-12-26)


### Features

* Implement Kitchen sample with user management and refactor Inertia for TypeScript ([#15](https://github.com/ztrata/dotnet/issues/15)) ([d1ca49e](https://github.com/ztrata/dotnet/commit/d1ca49e621831a2265ce8674e932085948d9eb6c))

## [0.1.0-preview.2](https://github.com/ztrata/dotnet/compare/v0.1.0-preview.1...v0.1.0-preview.2) (2026-12-25)


### Features

* add Ztrata.Data.Seeding for model factories and database seeders ([#11](https://github.com/ztrata/dotnet/issues/11)) ([e7105eb](https://github.com/ztrata/dotnet/commit/e7105eb4dc347d668f5197f11779d59e19b682d1))

## [0.1.0-preview.1](https://github.com/ztrata/dotnet/compare/v0.0.1...v0.1.0-preview.1) (2026-12-25)


### Features

* add cli commands ([#4](https://github.com/ztrata/dotnet/issues/4)) ([99c5a8a](https://github.com/ztrata/dotnet/commit/99c5a8a529c11f102abc4d2621e8678f526b53ef))
* Introduce job queueing system with IQueue and IShouldQueue interfaces ([b8a8cef](https://github.com/ztrata/dotnet/commit/b8a8cef7af27dfe5bc0e0834a0b06fd06e419b7a))
