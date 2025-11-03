/* eslint-disable */
// Firebase Functions v2 (Gen-2) — ChatGPT + ElevenLabs TTS (timeout 60s, time-budget aware)
// "Title:" / "Başlık:" etiketlerini metinden temizler; TTS de etiketi okumaz.

const { onRequest } = require("firebase-functions/v2/https");
const { defineSecret } = require("firebase-functions/params");
const axiosBase = require("axios");

const OPENAI_API_KEY = defineSecret("OPENAI_API_KEY");
const ELEVEN_API_KEY = defineSecret("ELEVEN_API_KEY"); // opsiyonel
const ELEVEN_DEFAULT_VOICE_ID = defineSecret("ELEVEN_DEFAULT_VOICE_ID"); // opsiyonel

function firstNonEmpty(obj, keys) {
  for (let i = 0; i < keys.length; i++) {
    const k = keys[i];
    const v = obj && obj[k];
    if (v !== undefined && v !== null) {
      const s = String(v).trim();
      if (s.length > 0) return s;
    }
  }
  return "";
}

// "Title:" / "Başlık:" etiketini düşürüp başlığı korur.
// Örnek giriş:
//   "**Title: Sun and Snowman**\n\nOnce upon a time..."
//   "Title: Sun and Snowman\n\nOnce upon a time..."
// Çıkış:
//   "Sun and Snowman\n\nOnce upon a time..."
function sanitizeTitleLabel(raw) {
  if (!raw || typeof raw !== "string") {
    const s = String(raw || "");
    return { title: "", body: s, merged: s };
  }
  let txt = raw.replace(/\r\n/g, "\n").trim();
  const lines = txt.split("\n");

  // ilk dolu satırı bul
  let i = 0;
  while (i < lines.length && lines[i].trim() === "") i++;
  let first = lines[i] ? lines[i].trim() : "";

  // "**Title: ....**" → "Title: ...."
  const bold = first.match(/^\*\*(.+?)\*\*$/);
  if (bold) first = bold[1].trim();

  // "Title:" | "Başlık:" yakala
  const m = first.match(/^(?:Title|Başlık)\s*[:\-]\s*(.+)$/i);
  if (m) {
    const title = m[1].trim().replace(/^\*\*|\*\*$/g, "");
    const body = lines.slice(i + 1).join("\n").trim();
    const merged = title + (body ? "\n\n" + body : "");
    return { title, body, merged };
  }
  return { title: "", body: txt, merged: txt };
}

exports.TestChatTTS = onRequest(
  {
    region: "europe-west1",
    cors: true,
    // invoker: "public"  // Organizasyon izin veriyorsa bırak, yoksa kaldır.
    timeoutSeconds: 60,   // 15 → 60
    memory: "256MiB",
    secrets: [OPENAI_API_KEY, ELEVEN_API_KEY, ELEVEN_DEFAULT_VOICE_ID],
  },
  async (req, res) => {
    const started = Date.now();
    try {
      if (req.method !== "POST") {
        return res.status(405).json({ ok: false, status: 405, error: "method_not_allowed" });
      }

      const body = req.body || {};
      const merged = { ...body, ...(body.params || {}), ...(body.data || {}), ...(body.payload || {}) };

      const prompt = firstNonEmpty(merged, ["prompt", "text", "message", "content", "input"]);
      if (!prompt) return res.status(400).json({ ok: false, status: 400, error: "prompt_required" });

      const openaiKey = OPENAI_API_KEY.value ? OPENAI_API_KEY.value() : "";
      if (!openaiKey) return res.status(500).json({ ok: false, status: 500, error: "missing_OPENAI_API_KEY" });

      // ---------- OpenAI (timeout ~20s) ----------
      const oa = await axiosBase.post(
        "https://api.openai.com/v1/chat/completions",
        {
          model: "gpt-4o-mini",
          temperature: 0.7,
          max_tokens: 220,
          messages: [
            { role: "system", content: "You are a helpful assistant. Answer clearly and concisely." },
            { role: "user", content: prompt },
          ],
        },
        {
          headers: { Authorization: "Bearer " + openaiKey, "Content-Type": "application/json" },
          timeout: 20000,
        }
      );

      let text = "";
      if (oa && oa.data && Array.isArray(oa.data.choices) && oa.data.choices.length > 0) {
        const msg = oa.data.choices[0] && oa.data.choices[0].message;
        if (msg && msg.content != null) text = String(msg.content).trim();
      }

      // "Title:" / "Başlık:" etiketini temizle
      const san = sanitizeTitleLabel(text);
      text = san.merged;

      // Zaman bütçesi: 60s limitte 50s üstüne çıktıysan TTS atla
      if (!text) return res.status(200).json({ ok: true, text: "", audioBase64: "" });
      if (Date.now() - started > 50000) {
        return res.status(200).json({ ok: true, text, audioBase64: "" });
      }

      // ---------- ElevenLabs (opsiyonel; timeout ~20s) ----------
      let audioBase64 = "";
      const elevenKey = ELEVEN_API_KEY.value ? ELEVEN_API_KEY.value() : "";
      if (elevenKey) {
        try {
          const providedVoice = merged && merged.voiceId ? String(merged.voiceId).trim() : "";
          const defaultVoice = (ELEVEN_DEFAULT_VOICE_ID.value && ELEVEN_DEFAULT_VOICE_ID.value()) || "21m00Tcm4TlvDq8ikWAM";
          const voiceId = providedVoice || defaultVoice;

          const tts = await axiosBase.post(
            "https://api.elevenlabs.io/v1/text-to-speech/" + encodeURIComponent(voiceId),
            {
              text,
              model_id: "eleven_multilingual_v2",
              voice_settings: {
                stability: 0.5,
                similarity_boost: 0.75,
                style: 0.5,
                use_speaker_boost: true,
              },
              output_format: "mp3_22050_32",
            },
            {
              headers: {
                "xi-api-key": elevenKey,
                Accept: "audio/mpeg",
                "Content-Type": "application/json",
              },
              responseType: "arraybuffer",
              timeout: 20000,
            }
          );
          if (tts && tts.data) audioBase64 = Buffer.from(tts.data).toString("base64");
        } catch (_e) {
          // TTS başarısızsa text yine dön
          audioBase64 = "";
        }
      }

      return res.status(200).json({ ok: true, text, audioBase64 });
    } catch (err) {
      const status = (err && err.response && err.response.status) || 500;
      let error = "unknown_error";
      try {
        if (err && err.response && err.response.data) {
          if (Buffer.isBuffer(err.response.data)) error = "http_" + status;
          else if (typeof err.response.data === "string") error = err.response.data.slice(0, 200);
          else error = JSON.stringify(err.response.data).slice(0, 200);
        } else if (err && err.message) error = err.message;
      } catch (_ee) {}
      return res.status(status).json({ ok: false, status, error });
    }
  }
);
