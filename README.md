# ShapekeyTransferHelper

Allows transferring shapekeys to your outfits via an ingame interface.

![ui1](https://github.com/user-attachments/assets/bc6c17d6-9af0-40d4-8049-6ac104897e8d)
![ui2](https://github.com/user-attachments/assets/fad251fe-9a7a-46f6-a5cd-9e83568eda4b)

## Requirements

- [Blender 3.3](https://www.blender.org/download/lts/3-3/)
- [CM3D2 Converter plugin](https://github.com/luvoid/Blender-CM3D2-Converter/releases)

## Usage

Set the path to your Blender installation via the `BlenderPath` setting, if necessary. (the default value should align with the default Blender 3.3 installation path)

- Press Ctrl-Shift-T while in the character editor to open the user interface.
- Create a source body from which shapekeys will be transferred to your outfits. Subsequent transfers will take longer time the more shapekeys you have on your source body.
- Click Shape in order to transfer the shapekeys from your source body to the target item. By default, the exported model will be saved in the `exports` folder. Move it to your Mod folder and reload your mods or restart the game.

[MaidLoader's](https://github.com/Pain-Brioche/COM3D2.MaidLoader?tab=readme-ov-file#quickmod) QuickMod function may be used in order to quickly load shaped models.

## Configuration

Settings are stored in `BepInEx\config\dev.meido.com3d2.shapekeytransferhelper.cfg` and may be changed using a text editor or a BepInEx configuration manager.

## Installing

Download the latest version from [the release page](../../releases/latest). Extract the archive contents into the root of your game directory. Make sure to keep `ShapekeyTransferHelper.dll` and `shapekey_transfer.py` in the same folder.
