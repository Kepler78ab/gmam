# 棒材 PES ↔ 二级跟踪 — GMAM Schema

> 依据：[棒材 PES 与二级跟踪通讯表.md](./棒材%20PES%20与二级跟踪通讯表.md)  
> 拼帧规则：现行 PES 外层（`STRU_MSG_HEAD` 22 字节 + 业务体 + `0x0A`）  
> Schema 文本：同级目录 [`棒材PES_schemas/`](./棒材PES_schemas/)，格式见 `src_gmam_schema_gen_py/docs/文件格式说明.md`

---

## 1. 整包形状（PES 标准）

```text
[ 外部头 22 字节 ] + [ 业务体 N 字节（本目录各 body schema） ] + [ 结束符 0x0A ]
```

| 偏移 | 字段 | 长度 | schema 名 | 说明 |
|------|------|------|-----------|------|
| 0 | `m_msgLength` | 6 | `msgLength` | 整包总长（头+体+结束符）十进制 ASCII，左贴空格垫 |
| 6 | `m_lineNum` | 5 | `lineNum` | 产线代码（如 `1450M`）；与体里 `LINE_CODE`(7) 不同槽位 |
| 11 | `m_msgNum` | 10 | `msgNum` | 电文号；头槽仅 10 字节，见 §3 |
| 21 | `m_msgType` | 1 | `msgType` | `D` 数据 / `A` 正应答 / `N` 负应答 / `H` 心跳 |

- 外部头 schema：[`pes_external_header.gmam.txt`](./棒材PES_schemas/pes_external_header.gmam.txt)  
- 组包顺序：先组业务体 → 算 `22 + body.size() + 1` 写入 `msgLength` → 拼头+体+`0x0A`  
- TCP 拆帧：`PesAscii`（6 位总长 + 尾 `0x0A`）

---

## 2. 电文一览 → body schema 文件

| 项目 | 电文号（FORM_ID） | 方向 | 体长(草案) | 整帧(22+体+1) | body schema |
|------|-------------------|------|------------|---------------|-------------|
| 轧制计划 | `BXL3BXL201` | PES→L2 | 117 | 140 | [`BXL3BXL201_轧制计划.gmam.txt`](./棒材PES_schemas/BXL3BXL201_轧制计划.gmam.txt) |
| 入炉实绩 | `BXL2BXL301` | L2→PES | 79 | 102 | [`BXL2BXL301_入炉实绩.gmam.txt`](./棒材PES_schemas/BXL2BXL301_入炉实绩.gmam.txt) |
| 出炉实绩 | `BXL2BXL302` | L2→PES | 181 | 204 | [`BXL2BXL302_出炉实绩.gmam.txt`](./棒材PES_schemas/BXL2BXL302_出炉实绩.gmam.txt) |
| 轧制实绩 | `BXL2BXL303` | L2→PES | 263 | 286 | [`BXL2BXL303_轧制实绩.gmam.txt`](./棒材PES_schemas/BXL2BXL303_轧制实绩.gmam.txt) |
| 轧制异常实绩 | `BXL2BXL304` | L2→PES | 103 | 126 | [`BXL2BXL304_轧制异常实绩.gmam.txt`](./棒材PES_schemas/BXL2BXL304_轧制异常实绩.gmam.txt) |
| 称重计划 | `BXL3BXL202` | PES→L2 | 135 | 158 | [`BXL3BXL202_称重计划.gmam.txt`](./棒材PES_schemas/BXL3BXL202_称重计划.gmam.txt) |
| 称重实绩 | `BXL2BXL305` | L2→PES | 144 | 167 | [`BXL2BXL305_称重实绩.gmam.txt`](./棒材PES_schemas/BXL2BXL305_称重实绩.gmam.txt) |
| 记名入库 | `BXL2BXL306` | L2→PES | 37 | 60 | [`BXL2BXL306_记名入库.gmam.txt`](./棒材PES_schemas/BXL2BXL306_记名入库.gmam.txt) |

字段名与通讯表一致（`FORM_ID`、`OPER_FLAG`…），便于对照。

---

## 3. 类型映射（通讯表 → GMAM）

| 通讯表 | GMAM `type` | 默认策略 |
|--------|-------------|---------|
| String | `Chars` | 左贴、空格垫、超长 `Truncate`（贴近旧 PES memcpy） |
| Integer | `Numeric` | `scale=0`，右贴、零垫，溢出 `FillChar`/`9` |
| decimal | `Numeric` | 见各字段 `scale`；报文中**不带小数点** |
| 空类型 | 按同名字段在其它电文的约定，或备注字面量推断 | 见 §4「暂定」 |

---

## 4. 字段宽度约定

通讯表大量「大小」为空。下表分两类：

- **表内明确**：直接采用  
- **暂定**：跨电文统一占位，**对接前必须与 PES/业务确认后改 schema**

### 4.1 表内明确

| 字段 | length | 备注 |
|------|--------|------|
| `FORM_ID` | 12 | 电文名最长 11（如 `BXL2BXL301`），右空格 |
| `OPER_FLAG` | 1 | `I`/`U`/`D` |
| `CHARGEFURNNO` | 1 | |
| `INFURNTMP` / `OUTFURNTMP` | 4 | 表为 String，按 Chars |
| `INFURNDATE` / `OUTFURNDATE` | 8 | |
| `INFURNTIME` / `OUTFURNTIME` | 6 | |
| `LINE_CODE` | 7 | 如 `HRM11`…`HRM17` |
| `MILL_LINE_STATUS` | 30 | 备注「30 位」；本草案按 30 字符串，非十进制压缩 |

### 4.2 暂定（待确认）

| 字段 | length | type / scale | 依据简述 |
|------|--------|--------------|----------|
| `ROLL_BATCH_NO` | 20 | Chars | 多电文共用批号 |
| `FURNACE_NO` | 12 | Chars | 炉号 |
| `PLAN_SEQ` | 4 | Chars | 计划顺序 |
| `PLAN_PIECE_COUNT` / `PIECE_COUNT` / `BUNDLE_COUNT` | 4 | Numeric/0 | 计数 |
| `STEEL_GRADE` | 16 | Chars | 钢种/材质 |
| `SPEC`（计划） | 30 | Chars | 例 `165*165*11800` |
| `SPEC`（轧制实绩） | 6 | Numeric/2 | 表写 decimal，按数值规格 |
| `WEIGHT` / `WEIGH_WEIGHT` / `THEO_WEIGHT` / 单件重量 | 8 | Numeric/3 | 重量 |
| `OPER_DATE` / `DATE` | 8 | Chars | `yyyyMMdd` |
| `OPER_SHIFT` / `OPER_GROUP` / `OPERATOR_*` | 1 | Chars | 班次班组 |
| `SERIAL_NO` | 8 | 入炉/出炉 Chars；轧制实绩 Numeric/0 | 表类型不一，按各电文 |
| `HEAT_*` / `SOAK_*` / `DISCHARGE_*` 温度类 | 5 | Numeric/1 | 平均/最大/最小 |
| `*_TIME`（在炉/段时间，非时刻） | 6 | Chars | 时长串 |
| `TOTAL_HEAT_TIME` | 6 | Chars | |
| `GAS_P` / `FURN_P` / `AFR` | 6 | Numeric/2 | 压力/空燃比 |
| `ROLL_FINISH_TIME` / `DATETIME` / `PROD_DATETIME` | 14 | Chars | `yyyyMMddHHmmss` |
| `ROUGHING_*` / `FINISHING_*` / `COOLING_BED_*` / `LAYING_HEAD_TEMP` | 5 | Numeric/1 | 温度 |
| `STANDn_ROLL_FORCE_ACT` | 6 | Numeric/1 | **草案含 STAND1…STAND8**；架数确认后增删 |
| `EXIT_SPEED` / 压力/辊速类设定 | 6 | Numeric/2 | |
| `FAN_ON_STATUS` | 1 | Chars | `Y`/`N` |
| `SEQ_NO` | 4 | Numeric/0 | |
| `STATUS` | 1 | Chars | `T`/`D` |
| `REASON` | 40 | Chars | |
| `LOCATION` | 4 | Chars | |
| `SENDER_CODE` / `RECEIVER_CODE` | 2 | Chars | 备注 `MS`/`WG` |
| `DIAMETER` / `LENGTH`（称重） | 6 | Numeric/2 | |
| `BUNDLE_NO` / `ORDER_NO` | 20 | Chars | |
| `IS_FIXED_LENGTH` / `IS_END` | 1 | Chars | `Y`/`N` |
| `NEG_DIFF_VALUE` | 6 | Numeric/3 | |

### 4.3 外部头 `msgNum` 与体 `FORM_ID`

| 槽位 | 宽度 | 本套电文名长度 |
|------|------|----------------|
| 头 `msgNum` | **10** | `BXLxBXLxxx` = **11** |
| 体 `FORM_ID` | **12** | 完整电文名左贴 |

对接时需与 PES 约定头里 10 字节怎么填（截断、别名码、或仅体带全名）。草案：**体填完整 `FORM_ID`；头 `msgNum` 暂填前 10 字符**（如 `BXL2BXL301` → `BXL2BXL30`），确认后改业务赋值即可，不必改 schema 宽度。

---

## 5. 组包伪代码

可粘贴的完整 schema 见 [§7](#7-可粘贴-c-schemaqvectorfielddetail)。

```cpp
// 1) 业务体（schema 见 §7.3）
DataContentBuilder body(schemaBXL2BXL301_ChargeActual());
QByteArray data = body.build(values, &errors);

// 2) 外部头（msgLength 组完再回填；schema 见 §7.1）
const int total = 22 + data.size() + 1;
QHash<QString, QString> headVals;
headVals["msgLength"] = QString::number(total); // Chars 左贴空格
headVals["lineNum"]   = "1450M";                // 按产线
headVals["msgNum"]    = "BXL2BXL30";            // 10 字节约定，待确认
headVals["msgType"]   = "D";
QByteArray head = DataContentBuilder(pesExternalHeaderSchema()).build(headVals, &errors);

// 3) 整帧
QByteArray frame = head + data + QByteArray(1, '\n');
```

应答 / 心跳：仅头 + `0x0A`（总长 23），`msgType`=`A`/`N`/`H`，心跳 `msgNum`=`9999999999`。

---

## 6. 维护说明

1. 通讯表补全「大小」后，只改正对应 `.gmam.txt` 的 `length`/`scale`，并同步改本文件 §4。  
2. `BXL2BXL303` 轧机架数确认后，调整 `STANDn_ROLL_FORCE_ACT` 行数。  
3. `MILL_LINE_STATUS` 若改为「二进制转十进制」传输，改为 `Numeric` 并缩短 `length`。  
4. 本草案**不**改变通讯表原文；宽度争议以对接方 ICD 为准。
5. 改 `.gmam.txt` 后请同步重生成 §7 C++ 代码块（可用同目录 `_gen_cpp_snippets.py` 辅助）。

---

## 7. 可粘贴 C++ schema（`QVector<FieldDetail>`）

> 与 [`棒材PES_schemas/`](./棒材PES_schemas/) 中 `.gmam.txt` 同步；由 schema 工具导出规则生成。
> 依赖：`#include "GmamTypes.h"`（及使用处的 `DataContentBuilder.h`）。整段复制到 `.cpp` 即可。
> 通讯表「大小」为空的字段，在对应行前标注：`// 暂定长度：通讯表未标注大小，对接前请确认`。

| 小节 | 函数名 | 对应电文 |
|------|--------|----------|
| 7.1 | `pesExternalHeaderSchema()` | PES 外部头 22B |
| 7.2 | `schemaBXL3BXL201_RollingPlan()` | 轧制计划 BXL3BXL201 |
| 7.3 | `schemaBXL2BXL301_ChargeActual()` | 入炉实绩 BXL2BXL301 |
| 7.4 | `schemaBXL2BXL302_DischargeActual()` | 出炉实绩 BXL2BXL302 |
| 7.5 | `schemaBXL2BXL303_RollingActual()` | 轧制实绩 BXL2BXL303 |
| 7.6 | `schemaBXL2BXL304_RollingAbnormal()` | 轧制异常实绩 BXL2BXL304 |
| 7.7 | `schemaBXL3BXL202_WeighPlan()` | 称重计划 BXL3BXL202 |
| 7.8 | `schemaBXL2BXL305_WeighActual()` | 称重实绩 BXL2BXL305 |
| 7.9 | `schemaBXL2BXL306_NamedInbound()` | 记名入库 BXL2BXL306 |

### 7.1 PES 外部头 22B

```cpp
static QVector<FieldDetail> pesExternalHeaderSchema()
{
    return QVector<FieldDetail>{
        { QStringLiteral("msgLength"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("lineNum"), FieldType::Chars, 5, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("msgNum"), FieldType::Chars, 10, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("msgType"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.2 轧制计划 BXL3BXL201

```cpp
static QVector<FieldDetail> schemaBXL3BXL201_RollingPlan()
{
    return QVector<FieldDetail>{
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("PLAN_SEQ"), FieldType::Chars, 4, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURNACE_NO"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("PLAN_PIECE_COUNT"), FieldType::Numeric, 4, 0, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STEEL_GRADE"), FieldType::Chars, 16, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SPEC"), FieldType::Chars, 30, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("WEIGHT"), FieldType::Numeric, 8, 3, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OPER_DATE"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OPER_SHIFT"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OPER_GROUP"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.3 入炉实绩 BXL2BXL301

```cpp
static QVector<FieldDetail> schemaBXL2BXL301_ChargeActual()
{
    return QVector<FieldDetail>{
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURNACE_NO"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SERIAL_NO"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("CHARGEFURNNO"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("INFURNTMP"), FieldType::Chars, 4, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("INFURNDATE"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("INFURNTIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("LINE_CODE"), FieldType::Chars, 7, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.4 出炉实绩 BXL2BXL302

```cpp
static QVector<FieldDetail> schemaBXL2BXL302_DischargeActual()
{
    return QVector<FieldDetail>{
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURNACE_NO"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SERIAL_NO"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("CHARGEFURNNO"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OUTFURNTMP"), FieldType::Chars, 4, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OUTFURNDATE"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OUTFURNTIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("LINE_CODE"), FieldType::Chars, 7, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE1_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE1_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE1_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE1_TIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE2_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE2_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE2_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("HEAT_ZONE2_TIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SOAK_ZONE_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SOAK_ZONE_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SOAK_ZONE_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SOAK_ZONE_TIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DISCHARGE_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DISCHARGE_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DISCHARGE_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("TOTAL_HEAT_TIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("GAS_P"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURN_P"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("AFR"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.5 轧制实绩 BXL2BXL303

```cpp
static QVector<FieldDetail> schemaBXL2BXL303_RollingActual()
{
    return QVector<FieldDetail>{
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SERIAL_NO"), FieldType::Numeric, 8, 0, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURNACE_NO"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STEEL_GRADE"), FieldType::Chars, 16, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SPEC"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("WEIGHT"), FieldType::Numeric, 8, 3, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_FINISH_TIME"), FieldType::Chars, 14, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("LINE_CODE"), FieldType::Chars, 7, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROUGHING_START_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROUGHING_START_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROUGHING_START_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FINISHING_START_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FINISHING_START_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FINISHING_START_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("COOLING_BED_AVG_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("COOLING_BED_TEMP_MAX"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("COOLING_BED_TEMP_MIN"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("MILL_LINE_STATUS"), FieldType::Chars, 30, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND1_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND2_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND3_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND4_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND5_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND6_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND7_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STAND8_ROLL_FORCE_ACT"), FieldType::Numeric, 6, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("EXIT_SPEED"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DESC_BOX_PRESSURE"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("WATER_THRU_PRESSURE"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("AIR_COOL_RT_SPEED"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FAN_ON_STATUS"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("WATER_TANK_PRESSURE"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("LAYING_HEAD_TEMP"), FieldType::Numeric, 5, 1, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.6 轧制异常实绩 BXL2BXL304

```cpp
static QVector<FieldDetail> schemaBXL2BXL304_RollingAbnormal()
{
    return QVector<FieldDetail>{
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SEQ_NO"), FieldType::Numeric, 4, 0, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STATUS"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("REASON"), FieldType::Chars, 40, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("LOCATION"), FieldType::Chars, 4, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DATETIME"), FieldType::Chars, 14, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("LINE_CODE"), FieldType::Chars, 7, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.7 称重计划 BXL3BXL202

```cpp
static QVector<FieldDetail> schemaBXL3BXL202_WeighPlan()
{
    return QVector<FieldDetail>{
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SENDER_CODE"), FieldType::Chars, 2, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("RECEIVER_CODE"), FieldType::Chars, 2, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STEEL_GRADE"), FieldType::Chars, 16, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DIAMETER"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("LENGTH"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("PIECE_COUNT"), FieldType::Numeric, 4, 0, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("WEIGHT"), FieldType::Numeric, 8, 3, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("BUNDLE_COUNT"), FieldType::Numeric, 4, 0, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DATE"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURNACE_NO"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ORDER_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OUTFURNDATE"), FieldType::Chars, 8, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OUTFURNTIME"), FieldType::Chars, 6, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.8 称重实绩 BXL2BXL305

```cpp
static QVector<FieldDetail> schemaBXL2BXL305_WeighActual()
{
    return QVector<FieldDetail>{
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("STEEL_GRADE"), FieldType::Chars, 16, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FURNACE_NO"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("BUNDLE_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("IS_FIXED_LENGTH"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("IS_END"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("DIAMETER"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("LENGTH"), FieldType::Numeric, 6, 2, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("PIECE_COUNT"), FieldType::Numeric, 4, 0, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("WEIGH_WEIGHT"), FieldType::Numeric, 8, 3, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("THEO_WEIGHT"), FieldType::Numeric, 8, 3, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("NEG_DIFF_VALUE"), FieldType::Numeric, 6, 3, Rounding::Truncate,
          OverflowPolicy::FillChar, '9',
          FieldAlign::ByType, '\0', '\0', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("PROD_DATETIME"), FieldType::Chars, 14, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OPERATOR_GROUP"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("OPERATOR_SHIFT"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("LINE_CODE"), FieldType::Chars, 7, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```

### 7.9 记名入库 BXL2BXL306

```cpp
static QVector<FieldDetail> schemaBXL2BXL306_NamedInbound()
{
    return QVector<FieldDetail>{
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("FORM_ID"), FieldType::Chars, 12, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        { QStringLiteral("OPER_FLAG"), FieldType::Chars, 1, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("SENDER_CODE"), FieldType::Chars, 2, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("RECEIVER_CODE"), FieldType::Chars, 2, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
        // 暂定长度：通讯表未标注大小，对接前请确认
        { QStringLiteral("ROLL_BATCH_NO"), FieldType::Chars, 20, 0, Rounding::Truncate,
          OverflowPolicy::Truncate, '9',
          FieldAlign::Left, ' ', ' ', MissingPolicy::TreatAsMissing },
    };
}
```
