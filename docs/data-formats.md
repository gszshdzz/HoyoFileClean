# 数据格式

JSON 数据结构定义在 `core/Models/FileDocuments.cs`。程序按内容识别压缩或未压缩的 Sophon 构建清单、本地补丁目标清单及本项目 JSON。导出使用下列格式，所有入口共用路径、大小、哈希与集合校验。

## 文件清单

```json
{
  "hashAlgorithm": "MD5",
  "fileCount": 1,
  "totalSize": 3,
  "files": [
    { "path": "Data/example.bin", "size": 3, "hash": "900150983cd24fb0d6963f7d28e17f72" }
  ]
}
```

`path` 是相对路径，分隔符统一为 `/`，保留大小写。大小单位为字节。`hash` 是小写整文件 MD5，当前只支持此算法。轻扫省略算法及哈希字段，不能据此判断内容一致。

导出不包含分块、目录、补丁计划或 `UnusedAssets`。空 manifest 集合被拒绝，空扫描目录合法。危险路径、Windows 保留名、重复路径、文件与父目录冲突、非法大小或 MD5、总大小溢出均拒绝。

识别命中可增加 `metadata`。再导入时根据有效文件条目重算，证据及冲突结构见 [manifest 识别](manifest-identification.md)。补丁来源可带 `manifestKind: "sophon-patch"`，导出、再导入及合并保留该标记。旧 JSON 和普通构建清单不增加该字段。两类元数据均不证明官方来源、目标版本或完整覆盖。

## 扫描范围

扫描清单额外包含 `scan` 对象。以下为轻扫示例。

```json
{
  "scan": {
    "root": "D:\\Game",
    "excludedDirectories": ["Cache"],
    "excludedFiles": ["settings.ini"],
    "skippedLinks": ["Data/link"],
    "mode": "light"
  }
}
```

`mode` 为 `light` 或 `heavy`，排除和跳过项相对根目录。可选 `scan.gameDetections` 保存原始识别记录，不保存中文。导入不访问源目录，兼容限制见 [游戏识别](game-identification.md)。

扫描跳过软链接、目录联接和其他重解析点。已明确排除的路径不重复计入跳过记录。扫描只反映枚举或读取时的状态，不能保证整个目录在扫描期间保持不变。

## 排除规则

```json
{
  "excludedDirectories": ["Cache", "Data/Optional"],
  "excludedFiles": ["settings.ini"]
}
```

桌面也可从扫描 JSON 的 `scan` 读取两个数组。整份成功才合并，规范化后去重。至少提供一个数组，另一项可省略，显式 `null` 拒绝。可用根内相对或绝对路径，不支持通配符。路径可尚不存在，不能排除根目录或根外路径。匹配统一分隔符、忽略大小写，目录排除包含后代，不影响相似前缀的其他目录。

## 比较报告

- `aInputs` 和 `bInputs` 保存两侧输入身份。
- `onlyA` 和 `onlyB` 保存独有条目。
- `different` 包含双方 `a`、`b` 条目及 `sizeDifferent`、`hashDifferent`、`hashCompared`。
- `outsideScope` 保存 `presentIn`（`a` 或 `b`）及 `file`。
- `summary` 统计各类数量、`matchedWithHash`（大小和 MD5 一致）、`matchedSizeOnly`（仅大小一致）。相同项不逐条输出。

比较对称，交换两侧后独有项及差异详情也交换。同侧重叠条目大小和 MD5 一致或大小一致且均未计算 MD5 时才去重。同侧冲突报错，两侧差异正常输出。双方都有 MD5 才比较哈希，否则只比较大小。

对侧声明的排除或跳过链接范围列为 `outsideScope`。多输入时范围取并集，但确实提供该路径时仍正常比较。独有项只表示本次输入集合的差异。核心导入时重新核对输入身份和报告内容。桌面不提供报告导入。

## JSON 写出

输出父目录须存在，拒绝覆盖已有文件。先写同目录唯一的 `.partial`，关闭成功后发布为最终 JSON。写入、关闭或发布失败可能留下 `.partial`，半成品不算成功结果。
