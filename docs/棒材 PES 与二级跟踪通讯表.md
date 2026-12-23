以下是各 Sheet 转换为 Markdown 表格的整理结果，可直接复制使用。

---

## 总则

| 项目 | 电文名称 | 传送方向 | 传送时机 | 链接 | 当前对接问题 |
|------|----------|----------|----------|------|--------------|
| 轧制计划 | BXL3BXL201 | PES->L2 |  | 轧制计划 |  |
| 入炉实绩 | BXL2BXL301 | L2->PES |  | 入炉实绩 |  |
| 出炉实绩 | BXL2BXL302 | L2->PES |  | 出炉实绩 |  |
| 轧制实绩 | BXL2BXL303 | L2->PES |  | 轧制实绩 |  |
| 轧制异常实绩 | BXL2BXL304 | L2->PES |  | 轧制异常实绩 |  |
| 称重计划 | BXL3BXL202 | PES->L2 |  | 称重计划 |  |
| 称重实绩 | BXL2BXL305 | L2->PES |  | 称重实绩 |  |
| 记名入库 | BXL2BXL306 | L2->PES |  | 记名入库 |  |

---

## 轧制计划

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 传送代号 | String | 12 |  |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| PLAN_SEQ | 计划顺序 | String |  |  |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |
| FURNACE_NO | 炉号 | String |  |  |
| PLAN_PIECE_COUNT | 计划支数 | Integer |  |  |
| STEEL_GRADE | 钢种 | String |  |  |
| SPEC | 规格 | String |  | 断面*长度 如：165*165*11800 |
| WEIGHT | 重量 | decimal |  |  |
| OPER_DATE | 操作日期 | String |  |  |
| OPER_SHIFT | 操作班次 | String |  |  |
| OPER_GROUP | 操作班组 | String |  |  |

---

## 入炉实绩

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID | String | 12 |  |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |
| FURNACE_NO | 炉号（炼钢） | String |  |  |
| SERIAL_NO | 流水号 | String |  |  |
| CHARGEFURNNO | 加热炉号 | String | 1 |  |
| INFURNTMP | 方坯入炉温度 | String | 4 |  |
| INFURNDATE | 装炉日期 | String | 8 |  |
| INFURNTIME | 装炉时间 | String | 6 |  |
| LINE_CODE | 产线别 | String | 7 |  |

---

## 出炉实绩

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID | String | 12 |  |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |
| FURNACE_NO | 炉号（炼钢） | String |  |  |
| SERIAL_NO | 流水号 | String |  |  |
| CHARGEFURNNO | 加热炉号 | String | 1 |  |
| OUTFURNTMP | 方坯出炉温度 | String | 4 |  |
| OUTFURNDATE | 出炉日期 | String | 8 |  |
| OUTFURNTIME | 出炉时间 | String | 6 |  |
| LINE_CODE | 产线别 | String | 7 | HRM11...HRM17 |
| HEAT_ZONE1_AVG_TEMP | 加热段一平均温度 | decimal |  |  |
| HEAT_ZONE1_TEMP_MAX | 加热段一温度最大值 | decimal |  |  |
| HEAT_ZONE1_TEMP_MIN | 加热段一温度最小值 | decimal |  |  |
| HEAT_ZONE1_TIME | 加热段一时间 | String |  |  |
| HEAT_ZONE2_AVG_TEMP | 加热段二平均温度 | decimal |  |  |
| HEAT_ZONE2_TEMP_MAX | 加热段二温度最大值 | decimal |  |  |
| HEAT_ZONE2_TEMP_MIN | 加热段二温度最小值 | decimal |  |  |
| HEAT_ZONE2_TIME | 加热段二时间 |  |  |  |
| SOAK_ZONE_AVG_TEMP | 均热段平均温度 | decimal |  |  |
| SOAK_ZONE_TEMP_MAX | 均热段温度最大值 | decimal |  |  |
| SOAK_ZONE_TEMP_MIN | 均热段温度最小值 | decimal |  |  |
| SOAK_ZONE_TIME | 均热段时间 |  |  |  |
| DISCHARGE_AVG_TEMP | 坯料出炉平均温度 | decimal |  |  |
| DISCHARGE_TEMP_MAX | 坯料出炉温度最大值 | decimal |  |  |
| DISCHARGE_TEMP_MIN | 坯料出炉温度最小值 | decimal |  |  |
| TOTAL_HEAT_TIME | 总在炉时间 | String |  |  |
| GAS_P | 煤气压力 | decimal |  |  |
| FURN_P | 炉膛压力 | decimal |  |  |
| AFR | 空燃比 | decimal |  |  |

---

## 轧制实绩

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID | String | 12 |  |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |
| SERIAL_NO | 流水号 | Integer |  |  |
| FURNACE_NO | 炉号（炼钢） | String |  |  |
| STEEL_GRADE | 钢种 | String |  |  |
| SPEC | 规格 | decimal |  |  |
| WEIGHT | 重量 | decimal |  |  |
| ROLL_FINISH_TIME | 轧制完成时间 | String |  | yyyyMMddHHmmss,热剪完成时间 |
| LINE_CODE | 产线别 | String | 7 |  |
| ROUGHING_START_AVG_TEMP | 粗轧开轧平均温度 | decimal |  |  |
| ROUGHING_START_TEMP_MAX | 粗轧开轧温度最大值 | decimal |  |  |
| ROUGHING_START_TEMP_MIN | 粗轧开轧温度最小值 | decimal |  | ； |
| FINISHING_START_AVG_TEMP | 精轧开轧平均温度 | decimal |  |  |
| FINISHING_START_TEMP_MAX | 精轧开轧温度最大值 | decimal |  |  |
| FINISHING_START_TEMP_MIN | 精轧开轧温度最小值 | decimal |  |  |
| COOLING_BED_AVG_TEMP | 上冷床平均温度 | decimal |  |  |
| COOLING_BED_TEMP_MAX | 上冷床温度最大值 | decimal |  |  |
| COOLING_BED_TEMP_MIN | 上冷床温度最小值 | decimal |  |  |
| MILL_LINE_STATUS | 各轧机离线/在线 | String |  | 30位二级制，每位代表一个闸机的启停，可以二进制转 10 进制传输，也可以直接转字符串传输 |
| STAND1、2、3...n_ROLL_FORCE_ACT | 各架轧制力实际值 | decimal |  | 多字段，STAND1_ROLL_FORCE_ACT表示第一架轧机轧制力实际值，取平均 |
| EXIT_SPEED | 出口速度 | decimal |  | 平均值 |
| DESC_BOX_PRESSURE | 除磷箱压力 | decimal |  | 设定值 |
| WATER_THRU_PRESSURE | 穿水压力 | decimal |  | 设定值 |
| AIR_COOL_RT_SPEED | 风冷辊道速度 | decimal |  | 设定值 |
| FAN_ON_STATUS | 风机开启 | String |  | Y 开启 N未开启 |
| WATER_TANK_PRESSURE | 水箱水压 | decimal |  | 设定值 |
| LAYING_HEAD_TEMP | 吐丝温度 | decimal |  | 平均值 |

---

## 轧制异常实绩

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID | String | 12 |  |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |
| SEQ_NO | 顺序号 | Integer |  |  |
| STATUS | 状态 | String |  | T 跳轧 D碎断 |
| REASON | 原因 | String |  |  |
| LOCATION | 位置 | String |  | T1炉前、T2炉后 D1、D2 |
| DATETIME | 时间 | String |  |  |
| LINE_CODE | 产线别 | String | 7 |  |

---

## 称重计划

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID |  |  | BXL3BXL202 |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| SENDER_CODE | 发送系统标识 |  |  | MS |
| RECEIVER_CODE | 接收系统标识 |  |  | WG |
| ROLL_BATCH_NO | 轧制批号 |  |  |  |
| STEEL_GRADE | 材质 |  |  |  |
| DIAMETER | 直径 |  |  |  |
| LENGTH | 长度 |  |  |  |
| PIECE_COUNT | 支数 |  |  |  |
| WEIGHT | 单件重量 |  |  |  |
| BUNDLE_COUNT | 捆数 |  |  |  |
| DATE | 日期 |  |  |  |
| FURNACE_NO | 炉号 |  |  |  |
| ORDER_NO | 订单号 |  |  |  |
| OUTFURNDATE | 出炉日期 |  |  |  |
| OUTFURNTIME | 出炉时间 |  |  |  |

---

## 称重实绩

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID | String | 12 | BXL2BXL305 |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |
| STEEL_GRADE | 钢种 | String |  |  |
| FURNACE_NO | 炉号 | String |  |  |
| BUNDLE_NO | 捆号 | String |  |  |
| IS_FIXED_LENGTH | 是否定尺 | String |  | Y/N |
| IS_END | 是否最后一捆 | String |  | Y/N |
| DIAMETER | 直径 | decimal |  |  |
| LENGTH | 长度 | decimal |  |  |
| PIECE_COUNT | 支数 | Integer |  |  |
| WEIGH_WEIGHT | 过磅重 | decimal |  |  |
| THEO_WEIGHT | 理论重 | decimal |  |  |
| NEG_DIFF_VALUE | 负差值 | decimal |  |  |
| PROD_DATETIME | 生产日期生产时间 | String |  |  |
| OPERATOR_GROUP | 班别 | String |  |  |
| OPERATOR_SHIFT | 班次 | String |  |  |
| LINE_CODE | 产线别 | String | 7 |  |

---

## 记名入库

| 字段名 | 中文字段 | 字段类型 | 大小 | 备注信息 |
|--------|----------|----------|------|----------|
| FORM_ID | 格式识别ID |  |  | BXL2BXL306 |
| OPER_FLAG | 操作类型 | String | 1 | I U D |
| SENDER_CODE | 发送系统标识 |  |  | MS |
| RECEIVER_CODE | 接收系统标识 |  |  | WG |
| ROLL_BATCH_NO | 轧制批号 | String |  |  |

---

说明：原表中部分“大小”“字段类型”为空的单元格，已按原样保留为空；总则表的“项目/电文名称”等列已去掉首列空列。可直接复制到 .md 文件中使用。