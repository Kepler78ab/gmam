#ifndef MODULE_GMAM_SCHEMALOADER_H
#define MODULE_GMAM_SCHEMALOADER_H

/**
 * @file SchemaLoader.h
 * @brief 从 .gmam.json 加载 data schema（路径相对 exe 目录）
 *
 * 格式约定见 docs/v0.0.4/设计说明.md §4。本版仅接受 kind=data。
 */

#include "GmamTypes.h"

#include <QString>
#include <QStringList>
#include <QVector>

namespace gmam {

/**
 * @brief 可执行文件所在目录（无尾斜杠，与 QCoreApplication::applicationDirPath 一致）。
 * @note 须已构造 QCoreApplication（或其子类）。
 */
QString applicationDir();

/**
 * @brief 解析 schema 路径：绝对路径原样；相对路径拼到 exe 目录（不相对 cwd）。
 */
QString resolveSchemaPath(const QString& pathOrRelative);

/**
 * @brief 从 JSON 文件加载 FieldDetail 列表。
 * @param pathOrRelative 绝对路径，或相对 exe 的路径（如 schemas/t9_data.gmam.json）
 * @param out 成功时写入完整 schema；失败时清空
 * @param errors 失败原因（可多条）
 * @return 解析与校验全部通过时为 true
 */
bool loadDataSchemaFile(const QString& pathOrRelative,
                        QVector<FieldDetail>& out,
                        QStringList& errors);

} // namespace gmam

#endif // MODULE_GMAM_SCHEMALOADER_H
