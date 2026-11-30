(() => {
  try {
    if (!/(^|\.)youtube(-nocookie)?\.com$/.test(location.hostname)) return;
    if (window.__veilYouTubeAds) return;
    window.__veilYouTubeAds = true;

    // 1. Remove ad data from player/browse responses.
    const AD_KEYS = ['adPlacements', 'playerAds', 'adSlots'];
    const prune = (o) => {
      try {
        if (!o || typeof o !== 'object') return o;
        for (const k of AD_KEYS) if (k in o) delete o[k];
        if (o.playerResponse && typeof o.playerResponse === 'object') prune(o.playerResponse);
        if (o.response && typeof o.response === 'object' && o.response.playerResponse) prune(o.response.playerResponse);
      } catch (e) {}
      return o;
    };
    const origParse = JSON.parse;
    JSON.parse = function () { return prune(origParse.apply(this, arguments)); };
    if (window.Response && Response.prototype.json) {
      const origJson = Response.prototype.json;
      Response.prototype.json = function () { return origJson.apply(this, arguments).then(prune); };
    }
    let initial;
    try {
      Object.defineProperty(window, 'ytInitialPlayerResponse', {
        configurable: true,
        get: () => initial,
        set: (v) => { initial = prune(v); },
      });
    } catch (e) {}

    // 2. Hide ad boxes.
    const css = [
      '#masthead-ad', '#player-ads', '.ytp-ad-module', '.ytp-ad-overlay-container', '.ytp-ad-overlay-slot',
      '.ytp-ad-image-overlay', '.ytp-ad-text-overlay', 'ytd-ad-slot-renderer', 'ytd-in-feed-ad-layout-renderer',
      'ytd-banner-promo-renderer', 'ytd-statement-banner-renderer', 'ytd-display-ad-renderer',
      'ytd-promoted-sparkles-web-renderer', 'ytd-promoted-video-renderer', 'ytd-companion-slot-renderer',
      'ytd-action-companion-ad-renderer', 'ytd-player-legacy-desktop-watch-ads-renderer', 'ytm-promoted-sparkles-web-renderer',
      'ytd-engagement-panel-section-list-renderer[target-id="engagement-panel-ads"]',
      'ytd-rich-item-renderer:has(ytd-ad-slot-renderer)', 'ytd-rich-section-renderer:has(ytd-ad-slot-renderer)',
    ].join(',') + '{display:none !important}';
    const addCss = () => {
      const s = document.createElement('style');
      s.textContent = css;
      (document.head || document.documentElement).appendChild(s);
    };
    if (document.documentElement) addCss();
    else new MutationObserver((_, o) => { if (document.documentElement) { o.disconnect(); addCss(); } }).observe(document, { childList: true });

    // Helpers for step 5: when YouTube refuses to play ("Ad blockers are not allowed"), use the embedded player.
    const blockText = /ad blockers? (are not allowed|violate)/i;
    const isBlocked = () => {
      if (document.querySelector('ytd-enforcement-message-view-model')) return true;
      const e = document.querySelector('yt-playability-error-supported-renderers, #error-screen, .ytp-error');
      return !!(e && blockText.test(e.textContent || ''));
    };
    const videoId = () => new URLSearchParams(location.search).get('v');
    const startAt = () => {
      const n = parseInt(new URLSearchParams(location.search).get('t') || '0', 10);
      return isFinite(n) && n > 0 ? n : 0;
    };
    let embedFor = null;
    const closeEmbed = () => {
      const f = document.getElementById('veil-embed');
      if (f) f.remove();
      embedFor = null;
    };
    const openEmbed = (id) => {
      const host = document.querySelector('#player-container-outer') || document.querySelector('#player');
      if (!host) return;
      embedFor = id;
      const old = document.querySelector('video.html5-main-video');
      if (old) { try { old.pause(); } catch (e) {} }
      host.style.setProperty('position', 'relative');
      const f = document.createElement('iframe');
      f.id = 'veil-embed';
      f.src = 'https://www.youtube-nocookie.com/embed/' + encodeURIComponent(id) + '?autoplay=1&rel=0' + (startAt() ? '&start=' + startAt() : '');
      f.allow = 'autoplay; fullscreen; encrypted-media; picture-in-picture';
      f.allowFullscreen = true;
      f.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;border:0;z-index:2000;background:#000';
      host.appendChild(f);
    };

    // 3 + 4. Fallbacks, checked a few times a second.
    const tick = () => {
      try {
        document.querySelectorAll('.ytp-ad-skip-button, .ytp-ad-skip-button-modern, .ytp-skip-ad-button, .ytp-ad-skip-button-container button, .ytp-ad-overlay-close-button, .ytp-ad-survey-skip-button')
          .forEach(b => b.click());
        const p = document.querySelector('.html5-video-player');
        const v = p && (p.querySelector('video.html5-main-video') || p.querySelector('video'));
        if (p && v) {
          const ad = p.classList.contains('ad-showing') || p.classList.contains('ad-interrupting');
          if (ad) {
            if (!v.__veilAd) v.__veilAd = { muted: v.muted, rate: v.playbackRate };
            v.muted = true;
            v.playbackRate = 16;
            if (isFinite(v.duration) && v.duration > 0 && v.currentTime < v.duration - 0.1) v.currentTime = v.duration;
          } else if (v.__veilAd) {
            v.muted = v.__veilAd.muted;
            v.playbackRate = v.__veilAd.rate;
            v.__veilAd = null;
          }
        }
        // "Experiencing interruptions? Find out more" and similar pop-ups/banners
        document.querySelectorAll('tp-yt-paper-toast, yt-notification-action-renderer, ytd-mealbar-promo-renderer, ytd-popup-container > *, yt-player-error-message-renderer')
          .forEach(el => {
            const t = el.textContent || '';
            if (t.length < 800 && /Experiencing interruptions/i.test(t)) el.style.setProperty('display', 'none', 'important');
          });
        const blocked = isBlocked();
        const wall = document.querySelector('ytd-enforcement-message-view-model');
        if (wall) {
          (wall.closest('tp-yt-paper-dialog') || wall).remove();
          document.querySelectorAll('tp-yt-iron-overlay-backdrop').forEach(e => e.remove());
          const vid = document.querySelector('video');
          if (vid && vid.paused) vid.play().catch(() => {});
        }
        // 5. Removing the pop-up does not bring the video back (the player is already refused), so play the same
        // video through YouTube's embedded player instead.
        if (location.pathname === '/watch') {
          const id = videoId();
          if (embedFor && embedFor !== id) closeEmbed();
          if (!embedFor && id && blocked) openEmbed(id);
        } else if (embedFor) {
          closeEmbed();
        }
      } catch (e) {}
    };
    setInterval(tick, 150);
    // React the moment the player switches into ad mode instead of waiting for the next tick.
    const watchPlayer = () => {
      const pl = document.querySelector('.html5-video-player');
      if (!pl || pl.__veilWatched) return !!pl;
      pl.__veilWatched = true;
      new MutationObserver(tick).observe(pl, { attributes: true, attributeFilter: ['class'] });
      return true;
    };
    const find = setInterval(() => { if (watchPlayer()) clearInterval(find); }, 500);
    document.addEventListener('yt-navigate-finish', () => { watchPlayer(); tick(); }, true);
  } catch (e) {}
})();