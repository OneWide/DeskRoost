# DeskRoost 素材与依赖

## 像素素材

| 内容 | 源码 |
| --- | --- |
| 房间、书桌与昼夜光照 | [diorama.mjs](../desktop/art/diorama.mjs) |
| 三位角色的造型和动作 | [cast.mjs](../desktop/art/lib/cast.mjs)、[guests.mjs](../desktop/art/guests.mjs) |
| [20 种伙伴](images/companions.png)与桌灯 | [partners.mjs](../desktop/art/partners.mjs) |
| 休眠、专属动作、配饰和异色 | [awards.mjs](../desktop/art/lib/awards.mjs) |
| 陈设和金杯 | [keepsakes.mjs](../desktop/art/lib/keepsakes.mjs) |
| 标识、封面和展示图 | [brand.mjs](../scripts/brand.mjs)、[showcase.mjs](../scripts/showcase.mjs)、[showcase_cards.py](../scripts/showcase_cards.py) |

修改像素素材后，运行 `node desktop/art/bake.mjs` 更新图集，再[重新构建桌景](../desktop/BUILD.md)。

## 致谢

角色设计参考了 [ZipZipPipe 的同人作品](https://www.bilibili.com/video/BV1tE9XBbErS/)和 [lmy414 整理的 AI 角色图鉴](https://github.com/lmy414/ai-chan-sheets)。

## 依赖

| 组件 | 用途 |
| --- | --- |
| .NET Framework 4.8、WinForms、Windows SQLite | 桌面窗口、动画与本地状态读取 |
| [Zstandard 1.6.0 x64](https://github.com/facebook/zstd) | 解压 dsh 日志，随包附带 [BSD-3-Clause 许可证](../desktop/vendor/zstd/LICENSE)和[校验值](../desktop/vendor/zstd/NOTICE.txt) |
| Node.js 24、`@napi-rs/canvas` 0.1.100 | 重绘像素素材、标识和演示动图 |
| Python 3.9+ | 运行[社区接入示例](../desktop/Community/emit.py) |
| Pillow | 生成 README 中的并排展示图 |

[MIT 许可证](../LICENSE)　[中文首页](../README.zh-CN.md)　[项目导览](PROJECT.md)
