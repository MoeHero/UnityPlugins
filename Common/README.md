# MoeGarden Common

A collection of common utilities and components for MoeGarden Unity projects.

## Overview

The Common module provides shared functionality across various MoeGarden tools and utilities. It includes localization support, UI components, and other reusable features that are commonly needed in Unity editor tools.

## Features

- **Localization System**: Multi-language support for Unity editor tools with easy language switching capability
- **Language Selector Component**: Pre-built UI component for selecting languages in editor windows
- **JSON-based Localization**: Support for localized text stored in JSON files
- **Cross-module Compatibility**: Designed to be used by other MoeGarden modules and tools

## Included Components

- `Localization<T>`: Generic localization manager for loading and retrieving translated text
- `LanguageSelector`: Static class providing easy-to-use language selector UI components
- `ILocalizationConfig`: Interface for defining localization configuration
- `LanguageSelector<T>`: Generic language selector implementation

## Usage

Other MoeGarden modules can reference this common library by adding it as a dependency in their `.asmdef` files.

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.