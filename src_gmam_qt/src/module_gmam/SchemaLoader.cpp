#include "SchemaLoader.h"

#include <QCoreApplication>
#include <QDir>
#include <QFile>
#include <QFileInfo>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QJsonParseError>
#include <QJsonValue>
#include <QSet>

namespace gmam {
namespace {

bool decodeCharCell(const QString& cell, char& out, QString& reason)
{
    const QString s = cell.trimmed();
    if (s == QLatin1String("\\0")) {
        out = '\0';
        return true;
    }
    if (s == QLatin1String("\\s")) {
        out = ' ';
        return true;
    }
    if (s == QLatin1String("\\\\")) {
        out = '\\';
        return true;
    }
    if (s.size() == 1) {
        out = s.at(0).toLatin1();
        return true;
    }
    if (s.startsWith(QLatin1String("\\x")) && s.size() == 4) {
        bool ok = false;
        const int v = s.mid(2).toInt(&ok, 16);
        if (!ok || v < 0 || v > 255) {
            reason = QStringLiteral("非法 \\xNN");
            return false;
        }
        out = static_cast<char>(v);
        return true;
    }
    reason = QStringLiteral("字符列非法（请用单字符或 \\0 \\s \\\\)");
    return false;
}

bool parseEnumType(const QString& s, FieldType& out)
{
    if (s == QLatin1String("Numeric")) {
        out = FieldType::Numeric;
        return true;
    }
    if (s == QLatin1String("Chars")) {
        out = FieldType::Chars;
        return true;
    }
    if (s == QLatin1String("Reserved")) {
        out = FieldType::Reserved;
        return true;
    }
    return false;
}

bool parseEnumRounding(const QString& s, Rounding& out)
{
    if (s == QLatin1String("Truncate")) {
        out = Rounding::Truncate;
        return true;
    }
    if (s == QLatin1String("Round")) {
        out = Rounding::Round;
        return true;
    }
    return false;
}

bool parseEnumOverflow(const QString& s, OverflowPolicy& out)
{
    if (s == QLatin1String("Error")) {
        out = OverflowPolicy::Error;
        return true;
    }
    if (s == QLatin1String("Truncate")) {
        out = OverflowPolicy::Truncate;
        return true;
    }
    if (s == QLatin1String("FillChar")) {
        out = OverflowPolicy::FillChar;
        return true;
    }
    return false;
}

bool parseEnumAlign(const QString& s, FieldAlign& out)
{
    if (s == QLatin1String("ByType")) {
        out = FieldAlign::ByType;
        return true;
    }
    if (s == QLatin1String("Left")) {
        out = FieldAlign::Left;
        return true;
    }
    if (s == QLatin1String("Right")) {
        out = FieldAlign::Right;
        return true;
    }
    return false;
}

bool parseEnumMissing(const QString& s, MissingPolicy& out)
{
    if (s == QLatin1String("TreatAsMissing")) {
        out = MissingPolicy::TreatAsMissing;
        return true;
    }
    if (s == QLatin1String("EmptyIsValue")) {
        out = MissingPolicy::EmptyIsValue;
        return true;
    }
    return false;
}

bool requireString(const QJsonObject& obj, const char* key, QString& out, QStringList& errors, int idx)
{
    if (!obj.contains(QLatin1String(key))) {
        errors << QStringLiteral("fields[%1] 缺少键 '%2'").arg(idx).arg(QLatin1String(key));
        return false;
    }
    const QJsonValue v = obj.value(QLatin1String(key));
    if (!v.isString()) {
        errors << QStringLiteral("fields[%1].%2 须为字符串").arg(idx).arg(QLatin1String(key));
        return false;
    }
    out = v.toString();
    return true;
}

bool requireInt(const QJsonObject& obj, const char* key, int& out, QStringList& errors, int idx)
{
    if (!obj.contains(QLatin1String(key))) {
        errors << QStringLiteral("fields[%1] 缺少键 '%2'").arg(idx).arg(QLatin1String(key));
        return false;
    }
    const QJsonValue v = obj.value(QLatin1String(key));
    if (!v.isDouble()) {
        errors << QStringLiteral("fields[%1].%2 须为数字").arg(idx).arg(QLatin1String(key));
        return false;
    }
    const double d = v.toDouble();
    if (d != static_cast<double>(static_cast<int>(d))) {
        errors << QStringLiteral("fields[%1].%2 须为整数").arg(idx).arg(QLatin1String(key));
        return false;
    }
    out = static_cast<int>(d);
    return true;
}

bool parseFieldObject(const QJsonObject& obj, int idx, FieldDetail& out, QStringList& errors)
{
    FieldDetail f;
    QString name;
    QString typeStr;
    QString roundingStr;
    QString overflowStr;
    QString alignStr;
    QString missingStr;
    QString overflowFillStr;
    QString padFillStr;
    QString missingFillStr;
    int length = 0;
    int scale = 0;

    bool ok = true;
    ok = requireString(obj, "name", name, errors, idx) && ok;
    ok = requireString(obj, "type", typeStr, errors, idx) && ok;
    ok = requireInt(obj, "length", length, errors, idx) && ok;
    ok = requireInt(obj, "scale", scale, errors, idx) && ok;
    ok = requireString(obj, "rounding", roundingStr, errors, idx) && ok;
    ok = requireString(obj, "overflow", overflowStr, errors, idx) && ok;
    ok = requireString(obj, "overflowFill", overflowFillStr, errors, idx) && ok;
    ok = requireString(obj, "align", alignStr, errors, idx) && ok;
    ok = requireString(obj, "padFill", padFillStr, errors, idx) && ok;
    ok = requireString(obj, "missingFill", missingFillStr, errors, idx) && ok;
    ok = requireString(obj, "missingPolicy", missingStr, errors, idx) && ok;
    if (!ok)
        return false;

    f.name = name.trimmed();
    if (f.name.isEmpty()) {
        errors << QStringLiteral("fields[%1]：name 不能为空").arg(idx);
        return false;
    }
    if (length <= 0) {
        errors << QStringLiteral("fields[%1]：length 必须为正整数").arg(idx);
        return false;
    }
    if (scale < 0) {
        errors << QStringLiteral("fields[%1]：scale 不能为负").arg(idx);
        return false;
    }

    if (!parseEnumType(typeStr, f.type)) {
        errors << QStringLiteral("fields[%1]：type 非法 '%2'").arg(idx).arg(typeStr);
        return false;
    }
    if (!parseEnumRounding(roundingStr, f.rounding)) {
        errors << QStringLiteral("fields[%1]：rounding 非法 '%2'").arg(idx).arg(roundingStr);
        return false;
    }
    if (!parseEnumOverflow(overflowStr, f.overflow)) {
        errors << QStringLiteral("fields[%1]：overflow 非法 '%2'").arg(idx).arg(overflowStr);
        return false;
    }
    if (!parseEnumAlign(alignStr, f.align)) {
        errors << QStringLiteral("fields[%1]：align 非法 '%2'").arg(idx).arg(alignStr);
        return false;
    }
    if (!parseEnumMissing(missingStr, f.missingPolicy)) {
        errors << QStringLiteral("fields[%1]：missingPolicy 非法 '%2'").arg(idx).arg(missingStr);
        return false;
    }

    QString reason;
    if (!decodeCharCell(overflowFillStr, f.overflowFill, reason)) {
        errors << QStringLiteral("fields[%1]：overflowFill %2").arg(idx).arg(reason);
        return false;
    }
    if (!decodeCharCell(padFillStr, f.padFill, reason)) {
        errors << QStringLiteral("fields[%1]：padFill %2").arg(idx).arg(reason);
        return false;
    }
    if (!decodeCharCell(missingFillStr, f.missingFill, reason)) {
        errors << QStringLiteral("fields[%1]：missingFill %2").arg(idx).arg(reason);
        return false;
    }

    f.length = length;
    f.scale = scale;
    out = f;
    return true;
}

} // namespace

QString applicationDir()
{
    return QCoreApplication::applicationDirPath();
}

QString resolveSchemaPath(const QString& pathOrRelative)
{
    const QString trimmed = pathOrRelative.trimmed();
    if (trimmed.isEmpty())
        return trimmed;

    const QFileInfo fi(trimmed);
    if (fi.isAbsolute())
        return QDir::cleanPath(trimmed);

    const QString base = applicationDir();
    if (base.isEmpty())
        return QDir::cleanPath(trimmed);

    return QDir::cleanPath(base + QLatin1Char('/') + trimmed);
}

bool loadDataSchemaFile(const QString& pathOrRelative,
                        QVector<FieldDetail>& out,
                        QStringList& errors)
{
    out.clear();
    errors.clear();

    const QString path = resolveSchemaPath(pathOrRelative);
    if (path.isEmpty()) {
        errors << QStringLiteral("路径为空");
        return false;
    }
    if (applicationDir().isEmpty()) {
        errors << QStringLiteral("applicationDir 为空（是否尚未创建 QCoreApplication？）");
        return false;
    }

    QFile file(path);
    if (!file.open(QIODevice::ReadOnly)) {
        errors << QStringLiteral("无法打开文件：%1（%2）").arg(path, file.errorString());
        return false;
    }
    const QByteArray raw = file.readAll();
    file.close();

    QJsonParseError pe;
    const QJsonDocument doc = QJsonDocument::fromJson(raw, &pe);
    if (pe.error != QJsonParseError::NoError) {
        errors << QStringLiteral("JSON 解析失败：%1（offset %2）")
                      .arg(pe.errorString())
                      .arg(pe.offset);
        return false;
    }
    if (!doc.isObject()) {
        errors << QStringLiteral("顶层必须是对象");
        return false;
    }

    const QJsonObject root = doc.object();
    if (!root.contains(QLatin1String("version")) || !root.value(QLatin1String("version")).isDouble()) {
        errors << QStringLiteral("缺少或非法 version");
        return false;
    }
    const int version = root.value(QLatin1String("version")).toInt();
    if (version != 1) {
        errors << QStringLiteral("不支持的 version=%1（本版仅 1）").arg(version);
        return false;
    }

    const QString kind = root.value(QLatin1String("kind")).toString();
    if (kind != QLatin1String("data")) {
        errors << QStringLiteral("本版仅支持 kind=data（当前为 '%1'）").arg(kind);
        return false;
    }

    if (!root.contains(QLatin1String("fields")) || !root.value(QLatin1String("fields")).isArray()) {
        errors << QStringLiteral("缺少 fields 数组");
        return false;
    }

    const QJsonArray fields = root.value(QLatin1String("fields")).toArray();
    QVector<FieldDetail> parsed;
    parsed.reserve(fields.size());
    QSet<QString> names;

    for (int i = 0; i < fields.size(); ++i) {
        const QJsonValue item = fields.at(i);
        if (!item.isObject()) {
            errors << QStringLiteral("fields[%1] 须为对象").arg(i);
            continue;
        }
        FieldDetail f;
        if (!parseFieldObject(item.toObject(), i, f, errors))
            continue;
        if (names.contains(f.name)) {
            errors << QStringLiteral("fields[%1]：name 重复 '%2'").arg(i).arg(f.name);
            continue;
        }
        names.insert(f.name);
        parsed.push_back(f);
    }

    if (!errors.isEmpty()) {
        out.clear();
        return false;
    }

    out = std::move(parsed);
    return true;
}

} // namespace gmam
