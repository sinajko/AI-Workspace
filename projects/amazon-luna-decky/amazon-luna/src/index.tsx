import {
  ButtonItem,
  DropdownItem,
  PanelSection,
  PanelSectionRow,
  TextField,
  ToggleField,
} from "@decky/ui";
import { callable, definePlugin, toaster } from "@decky/api";
import { useEffect, useState } from "react";
import { FaMoon } from "react-icons/fa";

interface LunaSettings {
  launch_options: string;
  framegen: number;
  performance_mode: boolean;
}

interface LunaStatus {
  installed: boolean;
  browser: string;
  running: boolean;
  url: string;
  settings: LunaSettings;
  lsfg: { wrapper: boolean; layer: boolean; lossless_scaling: boolean };
  version?: string;
  log_tail?: string;
}

interface LunaResult {
  ok: boolean;
  message: string;
}

const getStatus = callable<[], LunaStatus>("get_status");
const startLuna = callable<[], LunaResult>("start_luna");
const stopLuna = callable<[], LunaResult>("stop_luna");
const diagnose = callable<[], LunaResult>("diagnose");
const saveSettings = callable<
  [launch_options: string, framegen: number, performance_mode: boolean],
  LunaResult
>("save_settings");

function Content() {
  const [status, setStatus] = useState<LunaStatus | undefined>();
  const [busy, setBusy] = useState(false);
  const [launchOptions, setLaunchOptions] = useState("");
  const [framegen, setFramegen] = useState(0);
  const [performanceMode, setPerformanceMode] = useState(true);
  const [diagText, setDiagText] = useState("");
  const [lastMessage, setLastMessage] = useState("");

  const refresh = async () => {
    try {
      const s = await getStatus();
      setStatus(s);
      setLaunchOptions(s.settings.launch_options);
      setFramegen(s.settings.framegen);
      setPerformanceMode(s.settings.performance_mode);
    } catch (e) {
      console.error("Amazon Luna: Status fehlgeschlagen", e);
    }
  };

  useEffect(() => {
    refresh();
  }, []);

  const save = async (opts: string, fg: number, perf: boolean) => {
    try {
      const result = await saveSettings(opts, fg, perf);
      toaster.toast({ title: "Amazon Luna", body: result.message });
    } catch (e) {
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
    } catch (e) {
      toaster.toast({
        title: "Amazon Luna",
        body: "Start fehlgeschlagen. Ist Chrome installiert?",
      });
      console.error("Amazon Luna: Start fehlgeschlagen", e);
    } finally {
      setBusy(false);
      refresh();
    }
  };

  const onStop = async () => {
    setBusy(true);
    try {
      const result = await stopLuna();
      toaster.toast({ title: "Amazon Luna", body: result.message });
    } catch (e) {
      console.error("Amazon Luna: Beenden fehlgeschlagen", e);
    } finally {
      setBusy(false);
      refresh();
    }
  };

  const onDiagnose = async () => {
    setBusy(true);
    try {
      const result = await diagnose();
      setDiagText(result.message);
    } catch (e) {
      setDiagText("Diagnose fehlgeschlagen: " + String(e));
    } finally {
      setBusy(false);
      refresh();
    }
  };

  const statusText =
    status === undefined
      ? "Pruefe Browser ..."
      : !status.installed
        ? "Kein Chrome/Edge gefunden. Bitte im Desktop-Modus ueber Discover Google Chrome installieren, einmal oeffnen und auf luna.amazon.de einloggen."
        : status.running
          ? `Luna laeuft (${status.browser}).`
          : `Bereit: ${status.browser} ist installiert.`;

  const lsfgText =
    status === undefined
      ? ""
      : status.lsfg.wrapper || status.lsfg.layer
        ? `Framegen bereit: LSFG-VK gefunden${status.lsfg.lossless_scaling ? ", Lossless Scaling gefunden" : ", Lossless Scaling nicht gefunden (Steam, kostenpflichtig)"}.`
        : "Framegen: LSFG-VK nicht gefunden. Decky-Plugin LSFG-VK installieren und Lossless Scaling bei Steam kaufen/installieren.";

  return (
    <>
      <PanelSection title="Amazon Luna">
        <PanelSectionRow>
          <div style={{ padding: "4px 0" }}>{statusText}</div>
        </PanelSectionRow>
        <PanelSectionRow>
          <ButtonItem
            layout="below"
            disabled={busy || (status !== undefined && !status.installed)}
            onClick={onStart}
          >
            Amazon Luna starten
          </ButtonItem>
        </PanelSectionRow>
        {status?.running && (
          <PanelSectionRow>
            <ButtonItem layout="below" disabled={busy} onClick={onStop}>
              Luna beenden
            </ButtonItem>
          </PanelSectionRow>
        )}
        <PanelSectionRow>
          <ButtonItem layout="below" disabled={busy} onClick={onDiagnose}>
            Diagnose anzeigen
          </ButtonItem>
        </PanelSectionRow>
        {!!lastMessage && (
          <PanelSectionRow>
            <div style={{ padding: "4px 0", whiteSpace: "pre-wrap" }}>
              {lastMessage}
            </div>
          </PanelSectionRow>
        )}
        {!!diagText && (
          <PanelSectionRow>
            <div
              style={{
                padding: "4px 0",
                whiteSpace: "pre-wrap",
                fontSize: "12px",
                opacity: 0.85,
              }}
            >
              {diagText}
            </div>
          </PanelSectionRow>
        )}
        <PanelSectionRow>
          <div style={{ padding: "4px 0", opacity: 0.6, fontSize: "12px" }}>
            Version {status?.version ?? "4.0.0"} - Log: ~/amazon-luna.log
          </div>
        </PanelSectionRow>
      </PanelSection>
      <PanelSection title="Startoptionen">
        <PanelSectionRow>
          <TextField
            label="Eigene Startoptionen"
            description="Wie Steam-Startoptionen, werden an Chrome angehaengt. Beispiel: --disable-gpu-sandbox"
            value={launchOptions}
            onChange={(e) => setLaunchOptions(e.target.value)}
            onBlur={() => save(launchOptions, framegen, performanceMode)}
          />
        </PanelSectionRow>
        <PanelSectionRow>
          <ButtonItem
            layout="below"
            onClick={() => save(launchOptions, framegen, performanceMode)}
          >
            Startoptionen speichern
          </ButtonItem>
        </PanelSectionRow>
      </PanelSection>
      <PanelSection title="Framegen (LSFG-VK)">
        <PanelSectionRow>
          <div style={{ padding: "4px 0" }}>{lsfgText}</div>
        </PanelSectionRow>
        <PanelSectionRow>
          <DropdownItem
            label="Framegen"
            description="Aus, 2x, 3x oder 4x. Gilt ab dem naechsten Luna-Start."
            rgOptions={[
              { data: 0, label: "Aus" },
              { data: 2, label: "2x" },
              { data: 3, label: "3x" },
              { data: 4, label: "4x" },
            ]}
            selectedOption={framegen}
            onChange={(option) => {
              setFramegen(option.data);
              save(launchOptions, option.data, performanceMode);
            }}
          />
        </PanelSectionRow>
        <PanelSectionRow>
          <ToggleField
            label="Performance-Modus"
            description="Leichteres Modell, empfohlen. Weniger Latenz, etwas schlechtere Qualitaet."
            checked={performanceMode}
            onChange={(value) => {
              setPerformanceMode(value);
              save(launchOptions, framegen, value);
            }}
          />
        </PanelSectionRow>
        <PanelSectionRow>
          <div style={{ padding: "4px 0", opacity: 0.7 }}>
            Ehrlich: Luna ist ein Stream. Framegen geht nur, wenn Chrome
            ueber Vulkan laeuft, und kann Latenz und Artefakte bringen.
            2x + Performance-Modus ist der beste Start.
          </div>
        </PanelSectionRow>
      </PanelSection>
    </>
  );
}

export default definePlugin(() => {
  console.log("Amazon Luna Plugin wird geladen");
  return {
    name: "Amazon Luna",
    titleView: <div>Amazon Luna</div>,
    content: <Content />,
    icon: <FaMoon />,
    onDismount() {
      console.log("Amazon Luna Plugin entladen");
    },
  };
});
