import json
import sys
import time
import uno
from pathlib import Path
from com.sun.star.connection import NoConnectException
from com.sun.star.lang import DisposedException, IllegalArgumentException

context = uno.getComponentContext()
resolver = context.ServiceManager.createInstanceWithContext(
    "com.sun.star.bridge.UnoUrlResolver", context)
while True:
    try:
        remote = resolver.resolve(sys.argv[1])
        break
    except NoConnectException:
        time.sleep(0.1)

desktop = remote.ServiceManager.createInstanceWithContext("com.sun.star.frame.Desktop", remote)

def prop(name, value):
    item = uno.createUnoStruct("com.sun.star.beans.PropertyValue")
    item.Name = name
    item.Value = value
    return item


def preserve_body_table_flow(document):
    if not hasattr(document, "TextFrames"):
        return
    paragraph_relative = uno.getConstantByName("com.sun.star.text.RelOrientation.FRAME")
    explicit_position = uno.getConstantByName("com.sun.star.text.VertOrientation.NONE")
    for name in document.TextFrames.getElementNames():
        frame = document.TextFrames.getByName(name)
        info = frame.getPropertySetInfo()
        required = ("IsSplitAllowed", "IsFollowingTextFlow", "VertOrientRelation",
                    "VertOrient", "VertOrientPosition")
        if not all(info.hasPropertyByName(key) for key in required):
            continue
        if (not frame.IsSplitAllowed or frame.IsFollowingTextFlow
                or frame.VertOrientRelation != paragraph_relative
                or frame.VertOrient != explicit_position or frame.VertOrientPosition < 0
                or frame.getAnchor().getText() != document.Text):
            continue
        content = frame.getText().createEnumeration()
        tables = 0
        has_text = False
        while content.hasMoreElements():
            item = content.nextElement()
            if item.supportsService("com.sun.star.text.TextTable"):
                tables += 1
            elif item.getString().strip():
                has_text = True
        if tables == 1 and not has_text:
            # Split DOCX body tables must continue inside the next page's text area.
            # Keep page-relative positions, negative offsets and text boxes untouched.
            frame.IsFollowingTextFlow = True


options = (
    prop("Hidden", True),
    prop("ReadOnly", True),
    prop("OpenNewView", True),
    prop("Silent", True),
    prop("Referer", "private:OpenEvent"),
    prop("MacroExecutionMode", uno.getConstantByName("com.sun.star.document.MacroExecMode.NEVER_EXECUTE")),
    prop("UpdateDocMode", uno.getConstantByName("com.sun.star.document.UpdateDocMode.NO_UPDATE")),
)

print("ready", flush=True)
for line in sys.stdin:
    input_file, output_file, export_filter = json.loads(line)
    try:
        document = desktop.loadComponentFromURL(Path(input_file).as_uri(), "_blank", 0, options)
    except IllegalArgumentException:
        document = None
    if document is None:
        print("invalid-input", flush=True)
        continue
    exported = False
    reset_session = False
    try:
        if Path(input_file).suffix.lower() == ".docx" and export_filter == "writer_pdf_Export":
            preserve_body_table_flow(document)
        document.storeToURL(Path(output_file).as_uri(), (
            prop("FilterName", export_filter),
            prop("ConversionRequestOrigin", "CommandLine"),
        ))
        exported = True
    finally:
        try:
            document.close(True)
        except DisposedException:
            if not exported:
                raise
            # Export finished before the native process disconnected during close.
            # The caller validates the PDF and starts a fresh session for the next job.
            reset_session = True
    print("ok-reset" if reset_session else "ok", flush=True)
