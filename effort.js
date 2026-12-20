// MIT · 0DNANCY and dsh-codex-effort-slider contributors. See THIRD_PARTY_NOTICES.txt.
// Adapted from the Codex-only visual component. The four local sample steps are fixed.
function mountEffort(pop, selectedIdx, choose) {
  const motionReduced=()=>matchMedia('(prefers-reduced-motion: reduce)').matches;
  let codexMotionRaf=0;
  function cancelCodexMotionRaf(){
    cancelAnimationFrame(codexMotionRaf);
    codexMotionRaf=0;
  }
  const DRAG_THRESHOLD_PX = 3;
  const CODEX_TRACK_HEIGHT = 28;
  const CODEX_KNOB_SIZE = CODEX_TRACK_HEIGHT;
  const CODEX_KNOB_RADIUS = CODEX_KNOB_SIZE / 2;
  const CODEX_GOLDEN_RATIO = 0.6180339887498949;
  const CODEX_MIN_HEIGHT_SLOTS = 3;
  const CODEX_ENERGY_START = 1 / 3;
  const CODEX_ENERGY_END = 2 / 3;
  const CODEX_COLOR_BLUE = [77, 147, 248];
  const CODEX_COLOR_VIOLET = [147, 51, 234];
  const CODEX_COLOR_DEEP = [76, 29, 149];
  const CODEX_COLOR_TEXT_VIOLET = [139, 92, 246];
  const CODEX_STAR_COUNT = 22;
  const CODEX_STARFIELD_DURATION_FIXED = 2;
  const CODEX_STARFIELD_DURATION_SPREAD = 0.08;
  const CODEX_STARFIELD_MIN = 0.5;
  const CODEX_MOTION = Object.freeze({
    K: 20,
    A: 120,
    k: 40,
    amax: 240,
    vmax: 6,
    epsX: 0.0015,
    epsV: 0.02,
  });

  function codexClamp01(value) {
    if (!(value > 0)) return 0;
    return value > 1 ? 1 : value;
  }

  function codexClampAbs(value, limit) {
    if (value > limit) return limit;
    return value < -limit ? -limit : value;
  }

  function codexIndexFromPct(pct, count) {
    if (count <= 1) return 0;
    return Math.max(0, Math.min(count - 1, Math.round(codexClamp01(pct) * (count - 1))));
  }

  function codexPctFromIndex(index, count) {
    if (count <= 0) return 0;
    if (count === 1) return 1;
    const safe = Math.max(0, Math.min(count - 1, index));
    return safe / (count - 1);
  }

  function codexStarHash01(index, salt) {
    const value = ((index + 1) * salt * 2654435761) % 4294967296;
    return ((value >>> 8) % 1000) / 1000;
  }

  /**
   * Build deterministic low-discrepancy starfield positions separated in vertical slots.
   */
  function codexBuildParticles(count = CODEX_STAR_COUNT) {
    const total = Math.max(1, Math.round(count));
    const out = [];
    for (let i = 0; i < total; i += 1) {
      out.push({ y: 0, phase: ((i + 1) * CODEX_GOLDEN_RATIO) % 1 });
    }
    const byPhase = out.map((_, i) => i).sort((a, b) => out[a].phase - out[b].phase);
    let slots = null;
    for (let salt = 71; salt < 4000 && slots === null; salt += 1) {
      const candidate = out.map((_, i) => i).sort((a, b) => {
        const ha = codexStarHash01(a, salt);
        const hb = codexStarHash01(b, salt);
        return ha === hb ? a - b : ha - hb;
      });
      let ok = true;
      for (let k = 1; k < total && ok; k += 1) {
        if (Math.abs(candidate[k] - candidate[k - 1]) < CODEX_MIN_HEIGHT_SLOTS) ok = false;
      }
      if (ok) slots = candidate;
    }
    if (slots === null) {
      slots = out.map((_, i) => (i * 5) % total);
    }
    for (let rank = 0; rank < total; rank += 1) {
      out[byPhase[rank]].y = total > 1 ? 8 + (slots[rank] / (total - 1)) * 84 : 50;
    }
    return out;
  }

  const CODEX_PARTICLES = codexBuildParticles(CODEX_STAR_COUNT);

  function codexMixColor(from, to, t) {
    const k = codexClamp01(t);
    return [
      Math.round(from[0] + (to[0] - from[0]) * k),
      Math.round(from[1] + (to[1] - from[1]) * k),
      Math.round(from[2] + (to[2] - from[2]) * k),
    ];
  }

  function codexRgbOf(color) {
    return `rgb(${color[0]},${color[1]},${color[2]})`;
  }

  function codexIsOffLevel(level) {
    if (!level) return false;
    const candidates = typeof level === 'string' ? [level] : [level.id, level.key, level.name, level.label];
    for (let i = 0; i < candidates.length; i += 1) {
      if (typeof candidates[i] !== 'string') continue;
      const flat = candidates[i].replace(/\s+/g, '').toLowerCase();
      if (flat === 'off' || flat === 'none' || flat === '关闭' || flat === '關閉' || flat === '无' || flat === '冇' || flat === 'オフ') return true;
    }
    return false;
  }

  function codexEnergyFor(pct) {
    return codexClamp01((codexClamp01(pct) - CODEX_ENERGY_START) / (1 - CODEX_ENERGY_START));
  }

  function codexFillColorFor(pct) {
    const t = codexClamp01(pct);
    if (t <= CODEX_ENERGY_START) return codexRgbOf(CODEX_COLOR_BLUE);
    if (t <= CODEX_ENERGY_END) {
      return codexRgbOf(codexMixColor(CODEX_COLOR_BLUE, CODEX_COLOR_VIOLET, (t - CODEX_ENERGY_START) / (CODEX_ENERGY_END - CODEX_ENERGY_START)));
    }
    return codexRgbOf(codexMixColor(CODEX_COLOR_VIOLET, CODEX_COLOR_DEEP, (t - CODEX_ENERGY_END) / (1 - CODEX_ENERGY_END)));
  }

  function codexFillBackgroundFor(pct) {
    return `linear-gradient(90deg, ${codexRgbOf(CODEX_COLOR_BLUE)}, ${codexFillColorFor(pct)})`;
  }

  function codexValueColorFor(pct, level) {
    if (codexIsOffLevel(level)) return '';
    return codexRgbOf(codexMixColor(CODEX_COLOR_BLUE, CODEX_COLOR_TEXT_VIOLET, codexEnergyFor(pct)));
  }

  function codexSpeedFor(pct) {
    return Math.min(2, Math.max(0.55, 3 * codexClamp01(pct) - 1));
  }

  function codexParticleCountFor(pct) {
    return Math.round(codexEnergyFor(pct) * CODEX_PARTICLES.length);
  }

  function codexStarBrightnessFor(index) {
    return CODEX_STARFIELD_MIN + (1 - CODEX_STARFIELD_MIN) * codexStarHash01(index, 61);
  }

  function codexStarDurationFor(index) {
    const spread = 1 - CODEX_STARFIELD_DURATION_SPREAD + 2 * CODEX_STARFIELD_DURATION_SPREAD * codexStarHash01(index, 29);
    return CODEX_STARFIELD_DURATION_FIXED * spread;
  }

  function codexStarDelayFor(index, duration, particles = CODEX_PARTICLES) {
    const particle = particles[index];
    const phase = particle && typeof particle.phase === 'number' ? particle.phase : 0;
    const jitter = codexStarHash01(index, 53) * 0.03;
    return -((phase + jitter) % 1) * duration;
  }

  function codexStarLayerOpacityFor(pct) {
    return 0.6 + 0.4 * codexEnergyFor(pct);
  }

  function codexStarProgressFor(pct, count) {
    const anchor = count > 1 ? codexPctFromIndex(1, count) : 0;
    const span = 1 - anchor;
    return span > 1e-6 ? codexClamp01((codexClamp01(pct) - anchor) / span) : codexClamp01(pct);
  }

  function codexParticleReveal(index, progress, total = CODEX_STAR_COUNT) {
    const threshold = index / Math.max(1, total);
    return codexClamp01((codexClamp01(progress) - threshold) / 0.22);
  }

  function codexKnobOffsetOf(pct) {
    const t = Math.round(codexClamp01(pct) * 10000) / 10000;
    return `calc(${CODEX_KNOB_RADIUS}px + ${t} * (100% - ${CODEX_KNOB_RADIUS * 2}px))`;
  }

  function codexMotionSettled(m, p = CODEX_MOTION) {
    return Math.abs(m.target - m.x) < p.epsX && Math.abs(m.v) < p.epsV;
  }

  /**
   * Advance one frame of the brake-prediction + velocity-tracking motion controller.
   */
  function codexMotionStep(m, dt, p = CODEX_MOTION) {
    const e = m.target - m.x;
    let vAbs = p.K * Math.abs(e);
    const brake = Math.sqrt(2 * p.A * Math.abs(e));
    if (brake < vAbs) vAbs = brake;
    if (vAbs > p.vmax) vAbs = p.vmax;
    const vDesired = e > 0 ? vAbs : (e < 0 ? -vAbs : 0);
    m.a = codexClampAbs(p.k * (vDesired - m.v), p.amax);
    m.v = codexClampAbs(m.v + m.a * dt, p.vmax);
    if (e !== 0 && Math.abs(m.v * dt) >= Math.abs(e)) {
      m.x = m.target;
      m.v = 0;
      m.a = 0;
      return m;
    }
    const xRaw = m.x + m.v * dt;
    const xClamped = xRaw < 0 ? 0 : (xRaw > 1 ? 1 : xRaw);
    if (xClamped !== xRaw && ((xClamped === 0 && m.v < 0) || (xClamped === 1 && m.v > 0))) {
      m.v = 0;
      m.a = 0;
    }
    m.x = xClamped;
    if (codexMotionSettled(m, p)) {
      m.x = m.target;
      m.v = 0;
      m.a = 0;
    }
    return m;
  }

  const effortCore = {
    DRAG_THRESHOLD_PX,
    CODEX_TRACK_HEIGHT,
    CODEX_KNOB_SIZE,
    CODEX_KNOB_RADIUS,
    CODEX_GOLDEN_RATIO,
    CODEX_MIN_HEIGHT_SLOTS,
    CODEX_ENERGY_START,
    CODEX_ENERGY_END,
    CODEX_COLOR_BLUE,
    CODEX_COLOR_VIOLET,
    CODEX_COLOR_DEEP,
    CODEX_COLOR_TEXT_VIOLET,
    CODEX_STAR_COUNT,
    CODEX_STARFIELD_DURATION_FIXED,
    CODEX_STARFIELD_DURATION_SPREAD,
    CODEX_STARFIELD_MIN,
    CODEX_MOTION,
    CODEX_PARTICLES,
    codexClamp01,
    codexClampAbs,
    codexIndexFromPct,
    codexPctFromIndex,
    codexStarHash01,
    codexBuildParticles,
    codexMixColor,
    codexRgbOf,
    codexIsOffLevel,
    codexEnergyFor,
    codexFillColorFor,
    codexFillBackgroundFor,
    codexValueColorFor,
    codexSpeedFor,
    codexParticleCountFor,
    codexStarBrightnessFor,
    codexStarDurationFor,
    codexStarDelayFor,
    codexStarLayerOpacityFor,
    codexStarProgressFor,
    codexParticleReveal,
    codexKnobOffsetOf,
    codexMotionSettled,
    codexMotionStep,
  };
  function renderCodexEffortPopover(pop, ctx) {
    const steps = ctx.steps || [];
    const count = steps.length;
    if (count <= 0) return;

    let currentIdx = Math.max(0, Math.min(count - 1, ctx.selectedIdx || 0));
    const initPct = effortCore.codexPctFromIndex(currentIdx, count);
    const motion = { x: initPct, v: 0, a: 0, target: initPct };
    let dragging = false;
    let pointerActive = false;
    let downClientX = 0;
    let snapTargetIdx = currentIdx;
    let shownIdx = currentIdx;
    let lastAt = performance.now();
    let starAnimCache = null;

    const particles = effortCore.CODEX_PARTICLES;
    const ticksHtml = steps
      .map(
        (s, idx) =>
          `<span class="ag-cs-codex-tick" data-tick-idx="${idx}" data-on="${idx <= currentIdx ? '1' : '0'}" style="left:${effortCore.codexKnobOffsetOf(effortCore.codexPctFromIndex(idx, count))}" title="${s.display}"></span>`
      )
      .join('');

    const starsHtml = particles
      .map((p, idx) => {
        const dur = effortCore.codexStarDurationFor(idx);
        const delay = effortCore.codexStarDelayFor(idx, dur, particles);
        const bright = effortCore.codexStarBrightnessFor(idx);
        return `<span class="ag-cs-codex-star" style="top:${p.y.toFixed(3)}%;animation-duration:${dur.toFixed(3)}s;animation-delay:${delay.toFixed(3)}s"><span class="ag-cs-codex-star-dot" style="--ag-cs-codex-b:${bright.toFixed(3)};opacity:0"></span></span>`;
      })
      .join('');

    const initStep = steps[currentIdx] || steps[0];
    const effortTitle = '思考强度';
    pop.innerHTML = `
      <div class="ag-cs-codex-head">
        <span class="ag-cs-codex-title">${effortTitle}</span>
        <span class="ag-cs-codex-value">${initStep.display}</span>
      </div>
      <div class="ag-cs-codex-track" id="effort" role="slider" aria-describedby="scope" tabindex="0" aria-label="${effortTitle}" aria-valuemin="0" aria-valuemax="${Math.max(0, count - 1)}" aria-valuenow="${currentIdx}" aria-valuetext="${initStep.display}">
        <div class="ag-cs-codex-fill"></div>
        <div class="ag-cs-codex-energy"><div class="ag-cs-codex-sweep"></div></div>
        <div class="ag-cs-codex-stars">${starsHtml}</div>
        ${ticksHtml}
        <div class="ag-cs-codex-knob"></div>
      </div>
    `;

    const valEl = pop.querySelector('.ag-cs-codex-value');
    const track = pop.querySelector('.ag-cs-codex-track');
    const fillEl = pop.querySelector('.ag-cs-codex-fill');
    const energyEl = pop.querySelector('.ag-cs-codex-energy');
    const starsEl = pop.querySelector('.ag-cs-codex-stars');
    const knobEl = pop.querySelector('.ag-cs-codex-knob');
    const tickEls = Array.from(pop.querySelectorAll('.ag-cs-codex-tick'));
    const starTrackEls = Array.from(pop.querySelectorAll('.ag-cs-codex-star'));
    const starDotEls = Array.from(pop.querySelectorAll('.ag-cs-codex-star-dot'));

    const updateStarRates = (pct) => {
      const rate = motionReduced()
        ? Math.max(0.25, effortCore.codexSpeedFor(pct) / 2.6)
        : effortCore.codexSpeedFor(pct);
      if (!starAnimCache) {
        starAnimCache = starTrackEls.map((el) => {
          try {
            const list = typeof el.getAnimations === 'function' ? el.getAnimations() : [];
            return list && list.length > 0 ? list : null;
          } catch {
            return null;
          }
        });
      }
      for (let i = 0; i < starAnimCache.length; i += 1) {
        const anims = starAnimCache[i];
        if (!anims) continue;
        for (let a = 0; a < anims.length; a += 1) {
          try {
            anims[a].playbackRate = rate;
          } catch {}
        }
      }
    };

    const resolveKnobOffset = (pct) => {
      const trackW = track ? track.clientWidth || 0 : 0;
      if (trackW > effortCore.CODEX_KNOB_SIZE) {
        const px = effortCore.CODEX_KNOB_RADIUS + effortCore.codexClamp01(pct) * (trackW - effortCore.CODEX_KNOB_SIZE);
        return `${px.toFixed(2)}px`;
      }
      return effortCore.codexKnobOffsetOf(pct);
    };

    const applyShown = (shownPct, displayIdx) => {
      const clampedPct = effortCore.codexClamp01(shownPct);
      const safeIdx = Math.max(0, Math.min(count - 1, displayIdx));
      const st = steps[safeIdx] || steps[0];
      const energy = effortCore.codexEnergyFor(clampedPct);
      const knobOffset = resolveKnobOffset(clampedPct);

      pop.setAttribute('data-energy', energy > 0 ? '1' : '0');
      pop.style.setProperty('--ag-cs-codex-energy', String(energy));

      if (fillEl) {
        fillEl.style.width = knobOffset;
        fillEl.style.background = effortCore.codexFillBackgroundFor(clampedPct);
      }
      if (energyEl) {
        energyEl.style.width = knobOffset;
      }
      if (starsEl) {
        starsEl.style.width = knobOffset;
        starsEl.style.opacity = effortCore.codexStarLayerOpacityFor(clampedPct).toFixed(3);
      }
      if (knobEl) {
        knobEl.style.left = knobOffset;
      }

      const progress = effortCore.codexStarProgressFor(clampedPct, count);
      const glow = 0.45 + 0.55 * progress;
      for (let s = 0; s < starDotEls.length; s += 1) {
        const dot = starDotEls[s];
        const reveal = effortCore.codexParticleReveal(s, progress, starDotEls.length);
        const bright = effortCore.codexStarBrightnessFor(s) * glow;
        dot.style.setProperty('--ag-cs-codex-b', bright.toFixed(3));
        dot.style.opacity = reveal.toFixed(3);
      }
      updateStarRates(clampedPct);

      for (let t = 0; t < tickEls.length; t += 1) {
        tickEls[t].setAttribute('data-on', t <= safeIdx ? '1' : '0');
      }
      if (valEl && st) {
        if (valEl.textContent !== st.display) valEl.textContent = st.display;
        valEl.style.color = effortCore.codexValueColorFor(clampedPct, st);
      }
      if (track && st) {
        track.setAttribute('aria-valuenow', String(safeIdx));
        track.setAttribute('aria-valuetext', st.display);
      }
    };

    const runMotionLoop = () => {
      if (codexMotionRaf) return;
      const tick = (now) => {
        if (!pop.isConnected || !pop.matches(':popover-open')) {
          codexMotionRaf = 0;
          return;
        }
        const dt = Math.min(0.05, Math.max(0.001, (now - lastAt) / 1000));
        lastAt = now;
        effortCore.codexMotionStep(motion, dt);
        shownIdx = dragging ? effortCore.codexIndexFromPct(motion.x, count) : snapTargetIdx;
        applyShown(motion.x, shownIdx);
        if (!effortCore.codexMotionSettled(motion) && !motionReduced()) {
          codexMotionRaf = requestAnimationFrame(tick);
        } else {
          motion.x = motion.target;
          motion.v = 0;
          motion.a = 0;
          shownIdx = snapTargetIdx;
          applyShown(motion.target, snapTargetIdx);
          codexMotionRaf = 0;
        }
      };
      lastAt = performance.now();
      codexMotionRaf = requestAnimationFrame(tick);
    };

    const setTarget = (targetPct, nextIdx, commit) => {
      const clampedTarget = effortCore.codexClamp01(targetPct);
      const boundedIdx = Math.max(0, Math.min(count - 1, nextIdx));
      snapTargetIdx = boundedIdx;
      motion.target = clampedTarget;

      if (commit) {
        currentIdx = boundedIdx;
        const st = steps[boundedIdx];
        if (st) {
          ctx.selectStep(st, (resolvedDisplay) => {
            if (!pop.isConnected || !pop.matches(':popover-open')) return;
            if (resolvedDisplay && valEl && resolvedDisplay !== valEl.textContent) {
              valEl.textContent = resolvedDisplay;
            }
          });
        }
      }

      const trackW = track ? track.clientWidth || 0 : 0;
      if (motionReduced() || trackW <= 0 || typeof requestAnimationFrame !== 'function') {
        cancelCodexMotionRaf();
        motion.x = clampedTarget;
        motion.v = 0;
        motion.a = 0;
        shownIdx = boundedIdx;
        applyShown(clampedTarget, boundedIdx);
      } else {
        shownIdx = boundedIdx;
        applyShown(motion.x, boundedIdx);
        runMotionLoop();
      }
    };

    pop._syncEffortKnob = () => applyShown(motion.x, shownIdx);
    applyShown(initPct, currentIdx);

    if (track) {
      const pctFromClientX = (clientX) => {
        const r = track.getBoundingClientRect();
        const trackW = track.clientWidth || r.width || 1;
        const zoomScale = trackW > 0 && r.width > 0 ? r.width / trackW : 1;
        const localX = (clientX - r.left) / (zoomScale || 1);
        const usable = Math.max(1, trackW - effortCore.CODEX_KNOB_SIZE);
        return effortCore.codexClamp01((localX - effortCore.CODEX_KNOB_RADIUS) / usable);
      };

      track.addEventListener('pointerdown', (ev) => {
        if (ev.button !== 0 || !ev.isPrimary || pointerActive) return;
        ev.stopPropagation();
        pointerActive = true;
        dragging = false;
        downClientX = ev.clientX;
        try {
          track.setPointerCapture(ev.pointerId);
        } catch {}
        const pct = pctFromClientX(ev.clientX);
        const idx = effortCore.codexIndexFromPct(pct, count);
        setTarget(pct, idx, false);
      });

      track.addEventListener('pointermove', (ev) => {
        if (!pointerActive) return;
        if (!dragging && Math.abs(ev.clientX - downClientX) >= effortCore.DRAG_THRESHOLD_PX) {
          dragging = true;
          track.classList.add('is-dragging');
        }
        if (!dragging) return;
        const pct = pctFromClientX(ev.clientX);
        const idx = effortCore.codexIndexFromPct(pct, count);
        setTarget(pct, idx, false);
      });

      const finishPointer = (ev) => {
        if (!pointerActive) return;
        pointerActive = false;
        dragging = false;
        track.classList.remove('is-dragging');
        const pct = pctFromClientX(ev.clientX);
        const idx = effortCore.codexIndexFromPct(pct, count);
        setTarget(effortCore.codexPctFromIndex(idx, count), idx, true);
      };

      track.addEventListener('pointerup', finishPointer);
      const cancelDrag = () => {
        if (!pointerActive) return;
        pointerActive = dragging = false;
        track.classList.remove('is-dragging');
        setTarget(currentIdx / (count - 1), currentIdx, false);
      };
      track.addEventListener('pointercancel', cancelDrag);
      track.addEventListener('lostpointercapture', cancelDrag);
      pop.addEventListener('toggle', () => {
        if (!pop.matches(':popover-open')) cancelDrag();
        cancelCodexMotionRaf();
        motion.x = motion.target = currentIdx / (count - 1);
        motion.v = motion.a = 0;
        applyShown(motion.x, currentIdx);
      });
      track.addEventListener('keydown', (ev) => {
        let next = -1;
        if (ev.key === 'ArrowRight' || ev.key === 'ArrowUp') next = Math.min(count - 1, currentIdx + 1);
        else if (ev.key === 'ArrowLeft' || ev.key === 'ArrowDown') next = Math.max(0, currentIdx - 1);
        else if (ev.key === 'Home') next = 0;
        else if (ev.key === 'End') next = count - 1;
        if (next >= 0) {
          ev.preventDefault();
          setTarget(effortCore.codexPctFromIndex(next, count), next, true);
        }
      });
    }
  }

  const steps=['Low','Medium','High','XHigh'].map((display,i)=>({display,i}));
  renderCodexEffortPopover(pop, {steps,selectedIdx,selectStep:step=>choose(step.i,step.display)});
  choose(selectedIdx,steps[selectedIdx].display);
}
