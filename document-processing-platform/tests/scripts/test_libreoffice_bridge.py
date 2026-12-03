"""Run with Python 3 to check the UNO protocol without starting LibreOffice."""
import contextlib
import io
import json
from pathlib import Path
import runpy
import sys
import types
import unittest
from unittest.mock import patch


class DisposedException(Exception):
    pass


class IllegalArgumentException(Exception):
    pass


class Frame:
    def __init__(self, body, **changes):
        self.IsSplitAllowed = True
        self.IsFollowingTextFlow = False
        self.VertOrientRelation = 0
        self.VertOrient = 0
        self.VertOrientPosition = 377
        self.body = body
        self.content = [(True, "")]
        self.missing = set()
        for name, value in changes.items():
            setattr(self, name, value)

    def getPropertySetInfo(self):
        return types.SimpleNamespace(hasPropertyByName=lambda name: name not in self.missing)

    def getAnchor(self):
        return types.SimpleNamespace(getText=lambda: self.body)

    def getText(self):
        def make_item(is_table, text):
            return types.SimpleNamespace(
                supportsService=lambda name: is_table and name == "com.sun.star.text.TextTable",
                getString=lambda: text)

        def enumerate_content():
            remaining = list(self.content)
            return types.SimpleNamespace(
                hasMoreElements=lambda: bool(remaining),
                nextElement=lambda: make_item(*remaining.pop(0)))

        return types.SimpleNamespace(createEnumeration=enumerate_content)


class BridgeProtocolTests(unittest.TestCase):
    def run_bridge(self, close_error=None, export_error=None, frames=None,
                   body=None, extension=".rtf", export_state=None, export_filter="writer_pdf_Export"):
        calls = []

        class Document:
            Text = body
            TextFrames = types.SimpleNamespace(
                getElementNames=lambda: tuple(frames or {}),
                getByName=lambda name: frames[name])

            def storeToURL(self, url, properties):
                calls.append("export")
                if export_state is not None:
                    export_state.update({name: frame.IsFollowingTextFlow for name, frame in frames.items()})
                if export_error:
                    raise export_error

            def close(self, deliver_ownership):
                calls.append("close")
                if close_error:
                    raise close_error

        desktop = types.SimpleNamespace(loadComponentFromURL=lambda *args: Document())
        remote = types.SimpleNamespace(ServiceManager=types.SimpleNamespace(
            createInstanceWithContext=lambda *args: desktop))
        resolver = types.SimpleNamespace(resolve=lambda url: remote)
        context = types.SimpleNamespace(ServiceManager=types.SimpleNamespace(
            createInstanceWithContext=lambda *args: resolver))
        modules = {
            "uno": types.SimpleNamespace(
                getComponentContext=lambda: context,
                createUnoStruct=lambda name: types.SimpleNamespace(),
                getConstantByName=lambda name: 0),
            "com.sun.star.connection": types.SimpleNamespace(NoConnectException=ConnectionError),
            "com.sun.star.lang": types.SimpleNamespace(
                IllegalArgumentException=IllegalArgumentException, DisposedException=DisposedException),
        }
        bridge = Path(__file__).resolve().parents[2] / "src/Converters/DocumentProcessing.Converters.Office/LibreOfficeBridge.py"
        command = json.dumps([str(Path("document" + extension).resolve()), str(Path("document.pdf").resolve()), export_filter])
        output = io.StringIO()
        with patch.dict(sys.modules, modules), patch.object(sys, "argv", [str(bridge), "uno:test"]), \
                patch.object(sys, "stdin", io.StringIO(command + "\n")), contextlib.redirect_stdout(output):
            runpy.run_path(str(bridge), run_name="__main__")
        return output.getvalue().splitlines(), calls

    def test_normal_export_keeps_session(self):
        response, calls = self.run_bridge()
        self.assertEqual(["ready", "ok"], response)
        self.assertEqual(["export", "close"], calls)

    def test_disposal_after_export_requests_session_reset(self):
        response, calls = self.run_bridge(close_error=DisposedException("native engine closed"))
        self.assertEqual(["ready", "ok-reset"], response)
        self.assertEqual(["export", "close"], calls)

    def test_export_failure_is_not_accepted_as_success(self):
        with self.assertRaises(RuntimeError):
            self.run_bridge(export_error=RuntimeError("export failed"))

    def test_other_close_failure_is_not_accepted_as_success(self):
        with self.assertRaises(RuntimeError):
            self.run_bridge(close_error=RuntimeError("unexpected close failure"))

    def test_disposal_during_failed_export_is_not_accepted_as_success(self):
        with self.assertRaises(DisposedException):
            self.run_bridge(export_error=RuntimeError("export failed"), close_error=DisposedException("native engine closed"))


    def test_docx_body_table_follows_text_flow_before_export(self):
        for extension in [".docx", ".DOCX"]:
            with self.subTest(extension=extension):
                body = object()
                frame = Frame(body)
                exported = {}
                response, calls = self.run_bridge(frames={"table": frame}, body=body,
                                                  extension=extension, export_state=exported)
                self.assertEqual(["ready", "ok"], response)
                self.assertTrue(exported["table"])
                self.assertEqual(["export", "close"], calls)

    def test_frame_position_and_content_exclusions_are_preserved(self):
        body = object()
        variants = [
            {"VertOrientRelation": 7},  # page
            {"VertOrientRelation": 8},  # print area
            {"VertOrientPosition": -1},
            {"VertOrient": 1},
            {"IsSplitAllowed": False},
            {"body": object()},  # header/footer/nested text
            {"content": [(False, "text box")]},
            {"content": [(True, ""), (False, "additional text")]},
            {"content": [(True, ""), (True, "")]},
            {"missing": {"IsSplitAllowed"}},
        ]
        for values in variants:
            with self.subTest(values=values):
                frame = Frame(body)
                for name, value in values.items():
                    setattr(frame, name, value)
                self.run_bridge(frames={"excluded": frame}, body=body, extension=".docx")
                self.assertFalse(frame.IsFollowingTextFlow)

    def test_other_formats_do_not_receive_docx_frame_correction(self):
        body = object()
        for extension, export_filter in [(".rtf", "writer_pdf_Export"), (".doc", "writer_pdf_Export"),
                                          (".xlsx", "calc_pdf_Export"), (".pptx", "impress_pdf_Export"),
                                          (".docx", "calc_pdf_Export")]:
            with self.subTest(extension=extension, export_filter=export_filter):
                frame = Frame(body)
                self.run_bridge(frames={"table": frame}, body=body, extension=extension, export_filter=export_filter)
                self.assertFalse(frame.IsFollowingTextFlow)


if __name__ == "__main__":
    unittest.main()
