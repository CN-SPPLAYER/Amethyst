# 加载背景

在编译前把 PNG、JPG、JPEG 图片直接放入对应目录。图片会嵌入 Amethyst.dll，更换图片后需重新编译。使用 GitHub 构建时，请确保图片包含在构建所用的提交里。

Common 适用于全部地图。Skeld、MiraHQ、Polus、Dleks（镜像）、Airship、Fungle 分别用于对应地图。每 5 秒从通用和当前地图的图片中随机换图，交叉淡化 0.8 秒。没有可用图片时沿用原加载条。
