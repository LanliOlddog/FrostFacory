# FrostFacory

这是一个 Unity 第三人称小 demo，包含探索、交互、战斗、背包，以及冰霜主题能力相关的原型内容。

## 项目信息

- Unity 版本：2022.3.62f2
- 渲染管线：Universal Render Pipeline 14.0.12
- 输入系统：Unity Input System 1.14.0
- 主场景：`Assets/Scenes/SampleScene.unity`

## 目录说明

- `Assets/`：游戏脚本、场景、预制体、美术资源和导入的资源包。
- `Packages/`：Unity 包依赖清单和锁定文件。
- `ProjectSettings/`：Unity 项目配置。

`Library/`、`Temp/`、`Logs/`、`UserSettings/` 等 Unity 自动生成目录已通过 `.gitignore` 排除，不会提交到仓库。

## 打开项目

1. 安装 Unity `2022.3.62f2`，或兼容的 Unity 2022.3 LTS 编辑器。
2. 使用 Unity Hub 打开本仓库目录。
3. 等待 Unity 根据 `Packages/manifest.json` 自动恢复依赖包。
4. 打开 `Assets/Scenes/SampleScene.unity`，点击 Play 运行。

## 备注

这是一个原型/demo 项目。仓库中保留了部分导入资源和示例场景，因为 Unity 需要对应的 `.meta` 文件来维持资源引用关系。
