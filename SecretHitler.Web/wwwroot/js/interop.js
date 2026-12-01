window.shInterop = (() => {
  let audioCtx = null;

  function getCtx() {
    if (localStorage.getItem('sh_muted') === '1') return null;
    if (!audioCtx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (AC) audioCtx = new AC();
    }
    if (audioCtx && audioCtx.state === 'suspended') {
      audioCtx.resume().catch(() => {});
    }
    return audioCtx;
  }

  function tone(ctx, freq, duration, type = 'sine', gainVal = 0.12, delay = 0) {
    const now = ctx.currentTime + delay;
    const osc = ctx.createOscillator();
    const gain = ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, now);
    gain.gain.setValueAtTime(0.001, now);
    gain.gain.exponentialRampToValueAtTime(gainVal, now + 0.015);
    gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);
    osc.connect(gain);
    gain.connect(ctx.destination);
    osc.start(now);
    osc.stop(now + duration + 0.02);
  }

  return {
    getStorage: (k) => localStorage.getItem(k),
    setStorage: (k, v) => localStorage.setItem(k, v),
    removeStorage: (k) => localStorage.removeItem(k),
    replaceUrl: (url) => window.history.replaceState({}, '', url),
    copyText: async (text) => {
      try {
        await navigator.clipboard.writeText(text);
        return true;
      } catch {
        window.prompt('Link:', text);
        return false;
      }
    },
    scrollToBottom: (el) => {
      if (el) el.scrollTop = el.scrollHeight;
    },
    authMe: async () => {
      const r = await fetch('/api/auth/me', { credentials: 'same-origin' });
      return await r.json();
    },
    authPost: async (url, username, password) => {
      const r = await fetch(url, {
        method: 'POST',
        credentials: 'same-origin',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ username, password })
      });
      return await r.json();
    },
    authLogout: async () => {
      await fetch('/api/auth/logout', { method: 'POST', credentials: 'same-origin' });
    },
    playSound: (kind) => {
      const ctx = getCtx();
      if (!ctx) return;
      try {
        switch (kind) {
          case 'click':
            tone(ctx, 520, 0.06, 'triangle', 0.07);
            break;
          case 'notify':
            tone(ctx, 587, 0.12, 'sine', 0.09, 0);
            tone(ctx, 880, 0.16, 'sine', 0.09, 0.1);
            break;
          case 'vote_reveal':
            tone(ctx, 330, 0.14, 'triangle', 0.1, 0);
            tone(ctx, 440, 0.18, 'triangle', 0.12, 0.1);
            break;
          case 'liberal_policy':
            tone(ctx, 392, 0.18, 'sine', 0.11, 0);
            tone(ctx, 494, 0.18, 'sine', 0.11, 0.11);
            tone(ctx, 587, 0.3, 'sine', 0.12, 0.22);
            break;
          case 'fascist_policy':
            tone(ctx, 220, 0.22, 'sawtooth', 0.09, 0);
            tone(ctx, 185, 0.35, 'sawtooth', 0.1, 0.15);
            break;
          case 'gunshot':
            tone(ctx, 120, 0.25, 'sawtooth', 0.22, 0);
            tone(ctx, 75, 0.35, 'square', 0.16, 0.04);
            break;
          case 'victory':
            tone(ctx, 392, 0.18, 'triangle', 0.11, 0);
            tone(ctx, 494, 0.18, 'triangle', 0.11, 0.12);
            tone(ctx, 587, 0.18, 'triangle', 0.11, 0.24);
            tone(ctx, 784, 0.45, 'triangle', 0.14, 0.36);
            break;
          case 'defeat':
            tone(ctx, 293, 0.24, 'sawtooth', 0.08, 0);
            tone(ctx, 261, 0.24, 'sawtooth', 0.08, 0.2);
            tone(ctx, 220, 0.5, 'sawtooth', 0.1, 0.4);
            break;
        }
      } catch {}
    }
  };
})();
