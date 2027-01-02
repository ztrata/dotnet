# Changelog

## [0.1.0-preview.6](https://github.com/ztrata/dotnet/compare/v0.1.0-preview.5...v0.1.0-preview.6) (2027-01-02)


### Features

* keep background jobs in the app's database ([#130](https://github.com/ztrata/dotnet/issues/130)) ([cd9ff5c](https://github.com/ztrata/dotnet/commit/cd9ff5cfaa2c717c98bf1a48f017cc0cc0dbbddb))

## [0.1.0-preview.5](https://github.com/ztrata/dotnet/compare/v0.1.0-preview.4...v0.1.0-preview.5) (2027-01-02)


### ⚠ BREAKING CHANGES

* IQueueDriver.EnqueueAsync takes the delay of the job, and IQueue has a new EnqueueAsync overload with a delay.

### Features

* add a fake mailer for tests ([#123](https://github.com/ztrata/dotnet/issues/123)) ([30722ad](https://github.com/ztrata/dotnet/commit/30722ad9340dd7f7286d6ada2e1d8db3e28275c2))
* add auth pages to new React apps ([#127](https://github.com/ztrata/dotnet/issues/127)) ([7885393](https://github.com/ztrata/dotnet/commit/7885393066149008fbdd0cf636557fec3f0aaca7))
* add password reset and email confirmation ([#124](https://github.com/ztrata/dotnet/issues/124)) ([952776a](https://github.com/ztrata/dotnet/commit/952776a2bb165e917c1d747f2a0fc1e6af1f1d64))
* add queue metrics and health checks ([#116](https://github.com/ztrata/dotnet/issues/116)) ([4fe4b70](https://github.com/ztrata/dotnet/commit/4fe4b70155143ac647d58fbf73a59b9ef5638905))
* add tracing to routes, jobs and Inertia pages ([#115](https://github.com/ztrata/dotnet/issues/115)) ([1c1a972](https://github.com/ztrata/dotnet/commit/1c1a972860fef8611662fb7ca362a58ef48e4dd0))
* add ztrata make:mail ([#126](https://github.com/ztrata/dotnet/issues/126)) ([4bf35a1](https://github.com/ztrata/dotnet/commit/4bf35a11599abada2527d9c707bb2d3939daafed))
* add Ztrata.Authentication to sign users in ([#119](https://github.com/ztrata/dotnet/issues/119)) ([e2157f1](https://github.com/ztrata/dotnet/commit/e2157f17ea5fce56900dc31db9bb3dd5d7d46f2e))
* add Ztrata.Mail to send emails ([#117](https://github.com/ztrata/dotnet/issues/117)) ([47a3fea](https://github.com/ztrata/dotnet/commit/47a3feae4c58ea1c34153e4ce75172ee92f2d2b1))
* dispatch jobs with a delay ([#129](https://github.com/ztrata/dotnet/issues/129)) ([94c9ddb](https://github.com/ztrata/dotnet/commit/94c9ddbc3c73cd74f38d267000fea44291077246))
* Enhance authentication and settings with new UI components and features ([#128](https://github.com/ztrata/dotnet/issues/128)) ([2caf736](https://github.com/ztrata/dotnet/commit/2caf736858dbc196f04b9eede88f8bddfc8955b7))
* enhance authentication pages with new Vue components ([2caf736](https://github.com/ztrata/dotnet/commit/2caf736858dbc196f04b9eede88f8bddfc8955b7))
* implement settings pages for user account management ([2caf736](https://github.com/ztrata/dotnet/commit/2caf736858dbc196f04b9eede88f8bddfc8955b7))
* introduce appearance management and passkey functionality ([2caf736](https://github.com/ztrata/dotnet/commit/2caf736858dbc196f04b9eede88f8bddfc8955b7))
* refuse requests from other sites in apps that use cookies ([#112](https://github.com/ztrata/dotnet/issues/112)) ([69ff962](https://github.com/ztrata/dotnet/commit/69ff9623c937d3aade009d7e03161ec815d1ea64))
* send emails through the queue ([#121](https://github.com/ztrata/dotnet/issues/121)) ([10d3ddd](https://github.com/ztrata/dotnet/commit/10d3ddd1e3c82bc0d9ba747bce0d5f6024b72020))
* write emails as Razor components ([#118](https://github.com/ztrata/dotnet/issues/118)) ([612fd07](https://github.com/ztrata/dotnet/commit/612fd076011c46c9354ac84b45ba78fb516b72ea))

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
