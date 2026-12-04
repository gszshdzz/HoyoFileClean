# 星布谷地适配核查（2026-12-04）

## 范围与证据边界

核查 `config/` 的全部八份配置、核心识别与网络调用、已有核心和桌面专项测试。官方证据来自当天项目配置中的 `getGameBranches` 和 `getBuild` 响应，仅查询元数据，未下载清单或游戏资源，未访问真实安装目录。Context7 未找到 HoYoPlay 文档，不将接口响应当作公开兼容性承诺。未记录官方构建请求的 password 字段。

## 已实现与当前核对结果

- 游戏身份：本地 `PetitPlanet.exe` 命中 `hyg` 和本体 `game`；完整区服 `hyg_cn`／`hyg_global` 从 `config.ini` 的 `uapc` 读取，不凭共用程序名猜区服。
- 版本与插件：复用 `config.ini` 的 `game_version` 和动态 `plugin_<id>_version` 规则，不需要逐游戏、逐插件适配。缺少版本时不能自动获取；插件不等于资源包。
- 资源包：本地与清单配置都有中、英、日、韩四种语音路径；本地语音目录须存在非链接文件，空目录不算已发现包，不证明包完整。
- 清单识别：根执行文件识别本体，`PetitPlanet_Data/` 识别游戏族，语音路径识别包；普通本地清单不会凭路径推断区服和版本，官方网络来源使用响应身份。
- 官方服务：现有中国／全球服务的 launcher_id 均能返回唯一的目标 biz；两个 `getBuild` 请求均为 HTTP 200、retcode 0、版本 `1.0.0`，包集合均为 `game`、`zh-cn`、`en-us`、`ja-jp`、`ko-kr`，未发现额外包类别。
- 官方下载元数据：两服清单均为无加密、Zstandard 压缩，大小低于现有上限；资源主机分别为 `autopatchcn.hygxbgd.com`、`autopatchos.hygxbgd.com`，来自官方响应，无需新增固定域名名单。这里只核对元数据，未验证本轮清单下载、摘要、解压和解析。
- 自动获取：星布谷地不在 `IncompleteGames` 禁用名单；两服桌面模拟测试覆盖根据本地发现包锁定勾选、选择正确服务和版本、只下载需求包。此模拟不替代真实网络端到端验证。
- 文件预置：两服共用 `hyg`，本轮补充安装根目录 `PhotoAlbum` 截图排除，以及用户截图所示的 `PetitPlanet_Data/Persistent/PhData/` 子目录排除（图中有 `.cache`、`.tn`、`.up` 文件，不据后缀推断其他目录也应排除）；相似目录 `PhotoAlbumBackup`、`Persistent/PhDataBackup` 继续扫描。`Persistent` 仍按子路径排除而非整体排除，语音与其他资源仍扫描；热下载目录提示已存在。
- 展示与维护策略：`PresentationOptions` 和 `Maintenance` 为通用配置，未发现需要加入星布谷地专用名称或处理分支的依据。

## 明确缺口与待确认项

1. **渠道映射缺项**：`GameChannelRules.cs` 没有 `hyg_cn`／`hyg_global`。原始 `channel`／`sub_channel` 可被读取，但不会派生展示渠道 ID。不影响基础预置与按 biz、版本、包体执行的自动获取。需两服实际渠道字段及来源说明，不能照搬其他游戏数值，也不能仅凭 biz 判为 official。
   用户本轮暂无渠道证据，已明确暂不补映射；不阻塞有证据的文件预置交付。
2. **本地规则完备性待验证**：尚无本轮真实目录核查，不能确认启动、截图、切换语音或更新后产生的其他文件是否都已正确分类。需要正式安装目录的非敏感结构和比较结果；没有证据不追加排除。
3. **其他版本／布局／特殊包待验证**：当前官方目录只有五个包，未发现可据此新增的小包规则。其他安装布局、测试渠道或未来新增包不在本轮证据范围。
4. **预下载不是已验证能力**：当天两服 `pre_download` 均为 null；当前协议模型只读取 main，`PresentationOptions` 中的 predownload 展示映射不代表程序已实现查询预下载分支。若以后要比较预下载版本，应作为共用网络能力另定需求，而不是增加逐游戏特例。

README 的“规则待完善”保留：当前明确缺项是渠道展示映射，其余主要为真实安装和未来布局的证据不足，不等于现有主流程未实现。

## 本轮验证

- 修改测试后先运行 `GameIdentifierTests`：国服和国际服两例均因旧规则扫描到 `PhotoAlbum/sample.bin` 而失败，证明测试能捕获缺少截图排除的行为。
- 用户补充 `PhData` 截图后，先在测试中加入该子目录的三种文件和近似目录；两服均因缺少 `PhData` 排除而失败。仓库中的样本名称为虚构值，不保存截图中的目录编号和文件编号。
- 补充 `PhotoAlbum` 后运行核心 `GameIdentifierTests,GameExclusionPresetTests,ManifestIdentificationConfigTests`，以及补充 `PhData` 后重新构建运行同一组：两轮均已结束，Total 115、Failed 0、Errors 0、Not Run 1（显式真实样本测试未运行）；最终版本验证截图排除、相似目录保留及语音和其他资源继续扫描。
- 核心 `GameChannelRulesTests`：Total 23、Failed 0、Errors 0。
- 桌面 `NetworkReferenceTests`：Total 41、Failed 0、Errors 0，含两服星布谷地自动获取模拟用例。
- 未运行全量、真实安装样本、官方清单下载／解析或人工桌面验收。测试临时目录按现有 fixture 机制收尾，但未单独记录本轮目录标识以验证其消失；收尾检查发现未知归属目录，未读取或删除。无人工临时文件。

## 人工验收与后续所需证据

重新构建程序，选择星布谷地安装根目录，点击“读取游戏并加载预置排除”，确认目录列表有 `PhotoAlbum` 和 `PetitPlanet_Data/Persistent/PhData`；正式扫描结果中不应包含这两个目录内的文件，语音资源及未排除的其他 `Persistent` 文件仍应参与扫描。

补渠道映射只需提供区服、安装来源和 `channel`／`sub_channel` 原值，不需要账号、令牌或整份启动器配置。其他本地规则需要相对路径和文件类别，调查只读，不删除真实游戏文件。
