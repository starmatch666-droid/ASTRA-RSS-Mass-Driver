# ASTRA · RSS Mass Driver

**四轨电磁质量投射器 / Four-rail electromagnetic launcher for Kerbal Space Program**

[下载 v0.3.0 · Download](https://github.com/starmatch666-droid/ASTRA-RSS-Mass-Driver/releases/download/v0.3.0/RSSMassDriver-0.3.0.zip) · [机械动作预览 / Animation preview](media/MD20.mp4) · [English](#english)

![AR-20 geometry preview with example payload](media/MD20.png)

*几何模型预览，使用示例载荷。Geometry preview with a sample payload.*

## 中文

在 VAB 把货物装进整流罩，接上四轨发射架，设定目标圆轨。整船随炮架转向、倾转、充能，弹射后由虚拟加速场继续施力。插件调用 MechJebLib 的 PVG 求解器，并在末段修正轨道。这个科幻玩法不消耗推进剂。

**实测**　RSS 地球，20 G、30° 仰角，目标 300 km、28.7°。一次游戏内试飞完成后，远地点 300.4 km、近地点 299.6 km、倾角 28.70°。其他载荷与目标需自行验证。

| 投射底座 / Base | 发射架 / Launcher | 最大罩径 / Max fairing | 净空 / Bore |
|---|---|---|---|
| MD-10 | AR-10 | 15 m | 17 m |
| MD-20 | AR-20 | 25 m | 27 m |

### 安装与首次发射

1. 使用 KSP 1.12.5、ModuleManager 和带 MechJebLib.dll 的 MechJeb2。开发与试飞环境为 Real Solar System，支持 ReStock 模型路径。依赖须另装。
2. 退出游戏，解压发行包，把 GameData/RSSMassDriver 放入游戏 GameData。建议首次使用无人载荷和测试存档。
3. 在有效载荷分类搜索 MD 和 AR。从上往下竖直组装载荷、分离器、投射底座。先封闭整流罩，再将同口径发射架作为最后一个部件接到底部。不要用发射架作根部件，不要加发射夹。给炮身留出旋转净空。
4. 在发射架设置仰角与方位，在底座设置轨道和过载。自动模式载人 5 G、无人 20 G，自定义范围 1.5–50 G。自旋可调 0–30 RPM。
5. 关闭 SAS 和其他自动驾驶。右键 MD 打开 ASTRA 发射控制台，授权、开盖、启动 3 秒倒计时。直接启动按钮会跳过控制台。保持 1 倍速，不要切船、分级、抛罩或存读档。完成后核对轨道，手动抛罩并分离。

导轨没有独立碰撞体。紧急停止会释放载荷，必要时还原发射。暂不支持自动回收、重复装填和交会。移除插件前请备份存档，含这些零件的飞船可能无法加载。

## English

ASTRA replaces a conventional first stage with a rotating launch platform and a fictional propulsion field. MechJebLib PVG plans the ascent, followed by a terminal circularization controller. An RSS Earth flight targeting 300 km at 28.7° achieved **300.4 × 299.6 km at 28.70°** with a 20 g launch at 30° elevation.

1. Install ModuleManager and MechJeb2 including MechJebLib.dll separately. Tested on KSP 1.12.5 with RSS. ReStock model paths are supported. Merge the release GameData folder into your KSP installation while the game is closed.
2. Start with an uncrewed test save. Stack payload, decoupler and MD base vertically. Close the fairing and attach the matching AR launcher last, underneath the MD. Leave room for rotation. Avoid extra launch clamps.
3. Set elevation on AR and orbit targets on MD. Disable SAS and other autopilots. Open the ASTRA console on MD, authorize, open the safety cover and launch. The direct launch shortcut skips the console. The interface is in Chinese.
4. Stay at 1×. Avoid staging, switching vessels, saving or reloading during ascent. Verify the final orbit before manual fairing deployment and separation. Abort releases the payload. Revert if needed.

The rails are visual and have no independent colliders. Automatic recovery, reloading and rendezvous are outside this release. Back up saves before uninstalling.

## Build and tests

Run from Windows PowerShell with a local KSP installation and .NET Framework compiler.

~~~powershell
.\build.ps1 -KSP 'D:\Games\Kerbal Space Program'
~~~

The script builds into the ignored build directory and runs 32 vacuum trajectory cases plus synthetic handoff checks. The tests do not simulate Unity physics, UI or other mods. No game files or third-party libraries are included in the release. The release uses the same plugin binary as the flight above.

## License / 许可

[STARM-NC-1.0](LICENSE)

Only original code, configuration and documentation by starmatch666-droid are covered. Third-party material, including upstream text, assets and dependencies, remains subject to its original terms.

仅适用于本项目作者的原创代码、配置和文档。第三方内容沿用原许可。

### Noncommercial use / 非商业使用

[STARM-NC-1.0](LICENSE) applies only to the author’s original contributions. Free sharing and modifications require attribution. Free public videos and streams may earn platform ad revenue. Other commercial use requires written permission. Anthropic is excluded. Third-party terms remain in effect.

仅限作者原创部分。允许署名后免费转载和修改，免费公开的实况、展示、评测和教程可获得平台广告分成。其他商用须另获书面许可。禁止 Anthropic 使用。第三方内容沿用原授权。
