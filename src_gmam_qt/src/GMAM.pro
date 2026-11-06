QT = core

CONFIG += c++17 cmdline

include(module_gmam/module_gmam.pri)

# 已移出 module_gmam 的可选拼装工具（与 main.cpp 同级）
INCLUDEPATH += $$PWD

HEADERS += \
    HeaderTypes.h \
    HeaderBuilder.h \
    TelegramCompose.h \
    gmam_tests/GmamSelfTest.h

SOURCES += \
    HeaderBuilder.cpp \
    TelegramCompose.cpp \
    main.cpp \
    gmam_tests/GmamSelfTest.cpp

INCLUDEPATH += $$PWD/gmam_tests

# 将 gmam_tests/schemas 拷到 exe 旁（applicationDirPath()/schemas）
GMAM_SCHEMAS_SRC = $$PWD/gmam_tests/schemas
win32 {
    QMAKE_POST_LINK += \
        $$quote(cmd /c if not exist \"$$shell_path($$OUT_PWD/schemas)\" mkdir \"$$shell_path($$OUT_PWD/schemas)\") $$escape_expand(\\n\\t) \
        $$quote(cmd /c xcopy /E /Y /I \"$$shell_path($$GMAM_SCHEMAS_SRC)\" \"$$shell_path($$OUT_PWD/schemas)\") $$escape_expand(\\n\\t) \
        $$quote(cmd /c if exist \"$$shell_path($$OUT_PWD/debug)\" (if not exist \"$$shell_path($$OUT_PWD/debug/schemas)\" mkdir \"$$shell_path($$OUT_PWD/debug/schemas)\" & xcopy /E /Y /I \"$$shell_path($$GMAM_SCHEMAS_SRC)\" \"$$shell_path($$OUT_PWD/debug/schemas)\")) $$escape_expand(\\n\\t) \
        $$quote(cmd /c if exist \"$$shell_path($$OUT_PWD/release)\" (if not exist \"$$shell_path($$OUT_PWD/release/schemas)\" mkdir \"$$shell_path($$OUT_PWD/release/schemas)\" & xcopy /E /Y /I \"$$shell_path($$GMAM_SCHEMAS_SRC)\" \"$$shell_path($$OUT_PWD/release/schemas)\"))
} else {
    QMAKE_POST_LINK += \
        mkdir -p $$OUT_PWD/schemas && cp -R $$GMAM_SCHEMAS_SRC/. $$OUT_PWD/schemas/ ;
}

# Default rules for deployment.
qnx: target.path = /tmp/$${TARGET}/bin
else: unix:!android: target.path = /opt/$${TARGET}/bin
!isEmpty(target.path): INSTALLS += target
