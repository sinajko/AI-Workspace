const manifest = {"name":"Amazon Luna"};
const API_VERSION = 3;
const internalAPIConnection = window.__DECKY_SECRET_INTERNALS_DO_NOT_USE_OR_YOU_WILL_BE_FIRED_deckyLoaderAPIInit;
if (!internalAPIConnection) {
    throw new Error('[@decky/api]: Failed to connect to the loader as as the loader API was not initialized. This is likely a bug in Decky Loader.');
}
let api;
try {
    api = internalAPIConnection.connect(API_VERSION, manifest.name);
}
catch {
    api = internalAPIConnection.connect(1, manifest.name);
    console.warn(`[@decky/api] Requested API version ${API_VERSION} but the running loader only supports version 1. Some features may not work.`);
}
if (api._version != API_VERSION) {
    console.warn(`[@decky/api] Requested API version ${API_VERSION} but the running loader only supports version ${api._version}. Some features may not work.`);
}
const callable = api.callable;
const toaster = api.toaster;
const definePlugin = (fn) => {
    return (...args) => {
        return fn(...args);
    };
};

var DefaultContext = {
  color: undefined,
  size: undefined,
  className: undefined,
  style: undefined,
  attr: undefined
};
var IconContext = SP_REACT.createContext && /*#__PURE__*/SP_REACT.createContext(DefaultContext);

var _excluded = ["attr", "size", "title"];
function _objectWithoutProperties(e, t) { if (null == e) return {}; var o, r, i = _objectWithoutPropertiesLoose(e, t); if (Object.getOwnPropertySymbols) { var n = Object.getOwnPropertySymbols(e); for (r = 0; r < n.length; r++) o = n[r], -1 === t.indexOf(o) && {}.propertyIsEnumerable.call(e, o) && (i[o] = e[o]); } return i; }
function _objectWithoutPropertiesLoose(r, e) { if (null == r) return {}; var t = {}; for (var n in r) if ({}.hasOwnProperty.call(r, n)) { if (-1 !== e.indexOf(n)) continue; t[n] = r[n]; } return t; }
function _extends() { return _extends = Object.assign ? Object.assign.bind() : function (n) { for (var e = 1; e < arguments.length; e++) { var t = arguments[e]; for (var r in t) ({}).hasOwnProperty.call(t, r) && (n[r] = t[r]); } return n; }, _extends.apply(null, arguments); }
function ownKeys(e, r) { var t = Object.keys(e); if (Object.getOwnPropertySymbols) { var o = Object.getOwnPropertySymbols(e); r && (o = o.filter(function (r) { return Object.getOwnPropertyDescriptor(e, r).enumerable; })), t.push.apply(t, o); } return t; }
function _objectSpread(e) { for (var r = 1; r < arguments.length; r++) { var t = null != arguments[r] ? arguments[r] : {}; r % 2 ? ownKeys(Object(t), true).forEach(function (r) { _defineProperty(e, r, t[r]); }) : Object.getOwnPropertyDescriptors ? Object.defineProperties(e, Object.getOwnPropertyDescriptors(t)) : ownKeys(Object(t)).forEach(function (r) { Object.defineProperty(e, r, Object.getOwnPropertyDescriptor(t, r)); }); } return e; }
function _defineProperty(e, r, t) { return (r = _toPropertyKey(r)) in e ? Object.defineProperty(e, r, { value: t, enumerable: true, configurable: true, writable: true }) : e[r] = t, e; }
function _toPropertyKey(t) { var i = _toPrimitive(t, "string"); return "symbol" == typeof i ? i : i + ""; }
function _toPrimitive(t, r) { if ("object" != typeof t || !t) return t; var e = t[Symbol.toPrimitive]; if (void 0 !== e) { var i = e.call(t, r); if ("object" != typeof i) return i; throw new TypeError("@@toPrimitive must return a primitive value."); } return ("string" === r ? String : Number)(t); }
function Tree2Element(tree) {
  return tree && tree.map((node, i) => /*#__PURE__*/SP_REACT.createElement(node.tag, _objectSpread({
    key: i
  }, node.attr), Tree2Element(node.child)));
}
function GenIcon(data) {
  return props => /*#__PURE__*/SP_REACT.createElement(IconBase, _extends({
    attr: _objectSpread({}, data.attr)
  }, props), Tree2Element(data.child));
}
function IconBase(props) {
  var elem = conf => {
    var attr = props.attr,
      size = props.size,
      title = props.title,
      svgProps = _objectWithoutProperties(props, _excluded);
    var computedSize = size || conf.size || "1em";
    var className;
    if (conf.className) className = conf.className;
    if (props.className) className = (className ? className + " " : "") + props.className;
    return /*#__PURE__*/SP_REACT.createElement("svg", _extends({
      stroke: "currentColor",
      fill: "currentColor",
      strokeWidth: "0"
    }, conf.attr, attr, svgProps, {
      className: className,
      style: _objectSpread(_objectSpread({
        color: props.color || conf.color
      }, conf.style), props.style),
      height: computedSize,
      width: computedSize,
      xmlns: "http://www.w3.org/2000/svg"
    }), title && /*#__PURE__*/SP_REACT.createElement("title", null, title), props.children);
  };
  return IconContext !== undefined ? /*#__PURE__*/SP_REACT.createElement(IconContext.Consumer, null, conf => elem(conf)) : elem(DefaultContext);
}

// THIS FILE IS AUTO GENERATED
function FaMoon (props) {
  return GenIcon({"attr":{"viewBox":"0 0 512 512"},"child":[{"tag":"path","attr":{"d":"M283.211 512c78.962 0 151.079-35.925 198.857-94.792 7.068-8.708-.639-21.43-11.562-19.35-124.203 23.654-238.262-71.576-238.262-196.954 0-72.222 38.662-138.635 101.498-174.394 9.686-5.512 7.25-20.197-3.756-22.23A258.156 258.156 0 0 0 283.211 0c-141.309 0-256 114.511-256 256 0 141.309 114.511 256 256 256z"},"child":[]}]})(props);
}

const getStatus = callable("get_status");
const startLuna = callable("start_luna");
const stopLuna = callable("stop_luna");
const diagnose = callable("diagnose");
const saveSettings = callable("save_settings");
function Content() {
    const [status, setStatus] = SP_REACT.useState();
    const [busy, setBusy] = SP_REACT.useState(false);
    const [launchOptions, setLaunchOptions] = SP_REACT.useState("");
    const [framegen, setFramegen] = SP_REACT.useState(0);
    const [performanceMode, setPerformanceMode] = SP_REACT.useState(true);
    const [diagText, setDiagText] = SP_REACT.useState("");
    const [lastMessage, setLastMessage] = SP_REACT.useState("");
    const refresh = async () => {
        try {
            const s = await getStatus();
            setStatus(s);
            setLaunchOptions(s.settings.launch_options);
            setFramegen(s.settings.framegen);
            setPerformanceMode(s.settings.performance_mode);
        }
        catch (e) {
            console.error("Amazon Luna: Status fehlgeschlagen", e);
        }
    };
    SP_REACT.useEffect(() => {
        refresh();
    }, []);
    const save = async (opts, fg, perf) => {
        try {
            const result = await saveSettings(opts, fg, perf);
            toaster.toast({ title: "Amazon Luna", body: result.message });
        }
        catch (e) {
            console.error("Amazon Luna: Speichern fehlgeschlagen", e);
        }
    };
    const onStart = async () => {
        setBusy(true);
        try {
            await saveSettings(launchOptions, framegen, performanceMode);
            const result = await startLuna();
            setLastMessage(result.message);
            toaster.toast({ title: "Amazon Luna", body: result.message });
        }
        catch (e) {
            toaster.toast({
                title: "Amazon Luna",
                body: "Start fehlgeschlagen. Ist Chrome installiert?",
            });
            console.error("Amazon Luna: Start fehlgeschlagen", e);
        }
        finally {
            setBusy(false);
            refresh();
        }
    };
    const onStop = async () => {
        setBusy(true);
        try {
            const result = await stopLuna();
            toaster.toast({ title: "Amazon Luna", body: result.message });
        }
        catch (e) {
            console.error("Amazon Luna: Beenden fehlgeschlagen", e);
        }
        finally {
            setBusy(false);
            refresh();
        }
    };
    const onDiagnose = async () => {
        setBusy(true);
        try {
            const result = await diagnose();
            setDiagText(result.message);
        }
        catch (e) {
            setDiagText("Diagnose fehlgeschlagen: " + String(e));
        }
        finally {
            setBusy(false);
            refresh();
        }
    };
    const statusText = status === undefined
        ? "Pruefe Browser ..."
        : !status.installed
            ? "Kein Chrome/Edge gefunden. Bitte im Desktop-Modus ueber Discover Google Chrome installieren, einmal oeffnen und auf luna.amazon.de einloggen."
            : status.running
                ? `Luna laeuft (${status.browser}).`
                : `Bereit: ${status.browser} ist installiert.`;
    const lsfgText = status === undefined
        ? ""
        : status.lsfg.wrapper || status.lsfg.layer
            ? `Framegen bereit: LSFG-VK gefunden${status.lsfg.lossless_scaling ? ", Lossless Scaling gefunden" : ", Lossless Scaling nicht gefunden (Steam, kostenpflichtig)"}.`
            : "Framegen: LSFG-VK nicht gefunden. Decky-Plugin LSFG-VK installieren und Lossless Scaling bei Steam kaufen/installieren.";
    return (SP_JSX.jsxs(SP_JSX.Fragment, { children: [SP_JSX.jsxs(DFL.PanelSection, { title: "Amazon Luna", children: [SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx("div", { style: { padding: "4px 0" }, children: statusText }) }), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.ButtonItem, { layout: "below", disabled: busy || (status !== undefined && !status.installed), onClick: onStart, children: "Amazon Luna starten" }) }), status?.running && (SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.ButtonItem, { layout: "below", disabled: busy, onClick: onStop, children: "Luna beenden" }) })), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.ButtonItem, { layout: "below", disabled: busy, onClick: onDiagnose, children: "Diagnose anzeigen" }) }), !!lastMessage && (SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx("div", { style: { padding: "4px 0", whiteSpace: "pre-wrap" }, children: lastMessage }) })), !!diagText && (SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx("div", { style: {
                                padding: "4px 0",
                                whiteSpace: "pre-wrap",
                                fontSize: "12px",
                                opacity: 0.85,
                            }, children: diagText }) })), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsxs("div", { style: { padding: "4px 0", opacity: 0.6, fontSize: "12px" }, children: ["Version ", status?.version ?? "2.0.0", " - Log: ~/amazon-luna.log"] }) })] }), SP_JSX.jsxs(DFL.PanelSection, { title: "Startoptionen", children: [SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.TextField, { label: "Eigene Startoptionen", description: "Wie Steam-Startoptionen, werden an Chrome angehaengt. Beispiel: --disable-gpu-sandbox", value: launchOptions, onChange: (e) => setLaunchOptions(e.target.value), onBlur: () => save(launchOptions, framegen, performanceMode) }) }), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.ButtonItem, { layout: "below", onClick: () => save(launchOptions, framegen, performanceMode), children: "Startoptionen speichern" }) })] }), SP_JSX.jsxs(DFL.PanelSection, { title: "Framegen (LSFG-VK)", children: [SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx("div", { style: { padding: "4px 0" }, children: lsfgText }) }), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.DropdownItem, { label: "Framegen", description: "Aus, 2x, 3x oder 4x. Gilt ab dem naechsten Luna-Start.", rgOptions: [
                                { data: 0, label: "Aus" },
                                { data: 2, label: "2x" },
                                { data: 3, label: "3x" },
                                { data: 4, label: "4x" },
                            ], selectedOption: framegen, onChange: (option) => {
                                setFramegen(option.data);
                                save(launchOptions, option.data, performanceMode);
                            } }) }), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx(DFL.ToggleField, { label: "Performance-Modus", description: "Leichteres Modell, empfohlen. Weniger Latenz, etwas schlechtere Qualitaet.", checked: performanceMode, onChange: (value) => {
                                setPerformanceMode(value);
                                save(launchOptions, framegen, value);
                            } }) }), SP_JSX.jsx(DFL.PanelSectionRow, { children: SP_JSX.jsx("div", { style: { padding: "4px 0", opacity: 0.7 }, children: "Ehrlich: Luna ist ein Stream. Framegen geht nur, wenn Chrome ueber Vulkan laeuft, und kann Latenz und Artefakte bringen. 2x + Performance-Modus ist der beste Start." }) })] })] }));
}
var index = definePlugin(() => {
    console.log("Amazon Luna Plugin wird geladen");
    return {
        name: "Amazon Luna",
        titleView: SP_JSX.jsx("div", { children: "Amazon Luna" }),
        content: SP_JSX.jsx(Content, {}),
        icon: SP_JSX.jsx(FaMoon, {}),
        onDismount() {
            console.log("Amazon Luna Plugin entladen");
        },
    };
});

export { index as default };
//# sourceMappingURL=index.js.map
