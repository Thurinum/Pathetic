# Pathetic Path Tracer
[![Windows x64](https://github.com/Thurinum/Pathetic/actions/workflows/windows.yml/badge.svg)](https://github.com/Thurinum/Pathetic/actions/workflows/windows.yml) [![macOS 15](https://github.com/Thurinum/Pathetic/actions/workflows/macos.yml/badge.svg)](https://github.com/Thurinum/Pathetic/actions/workflows/macos.yml)

Path tracer GPU en C# / Slang (Vulkan), développé en équipe.

## Équipe

- Maxime Gagnon
- William Boulanger
- Youssef Ben Arbia

## Télécharger / exécuter

Les builds sont produits par GitHub Actions à chaque push sur `master` (onglet **Actions**, artefact téléchargeable en zip) :

- **macOS (Apple silicon)** : `Pathetic-macos-arm64.zip`, macOS 26 ou plus récent. L'app n'est pas notarisée : au premier lancement, clic droit sur `Pathetic.app` puis **Ouvrir**.
- **Windows (x64)** : `Pathetic-windows-x64.zip`, décompresser puis lancer `Pathetic\Pathetic.App.exe` (pilote GPU compatible Vulkan requis).

## Compiler depuis les sources

```
dotnet build Pathetic.slnx --configuration Release
```

Prérequis : SDK .NET 11.
