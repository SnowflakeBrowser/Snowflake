(() => {
  try {
    if (location.protocol === 'veil:' || location.protocol === 'data:') return;
    const C = __CONFIG__;
    const host = location.hostname.toLowerCase();
    // The shield button switches all of this off for a site (and for the frames embedded in it, like a game).
    const matches = (h) => (C.relaxed || []).some(d => d && (h === d || h.endsWith('.' + d)));
    let topHost = host;
    try { if (location.ancestorOrigins && location.ancestorOrigins.length) topHost = new URL(location.ancestorOrigins[location.ancestorOrigins.length - 1]).hostname.toLowerCase(); } catch (e) {}
    if (matches(host) || matches(topHost)) return;
    const put = (obj, name, value) => { try { Object.defineProperty(obj, name, { value: value, configurable: true, writable: true }); } catch (e) {} };
    const getter = (obj, name, fn) => { try { Object.defineProperty(obj, name, { get: fn, configurable: true }); } catch (e) {} };
    const callSite = (C.allow || []).some(d => d && (host === d || host.endsWith('.' + d)));
    if (C.webrtc && !callSite) {
      ['RTCPeerConnection', 'webkitRTCPeerConnection', 'RTCSessionDescription', 'RTCIceCandidate', 'RTCDataChannel']
        .forEach(n => put(window, n, undefined));
    }
    if (C.beacons) {
      put(Navigator.prototype, 'sendBeacon', function () { return true; });
      const strip = () => document.querySelectorAll('a[ping],area[ping]').forEach(a => a.removeAttribute('ping'));
      document.addEventListener('DOMContentLoaded', strip);
      document.addEventListener('mouseover', strip, true);
    }
    if (C.hardware) {
      getter(Navigator.prototype, 'hardwareConcurrency', () => 4);
      getter(Navigator.prototype, 'deviceMemory', () => 8);
      put(Navigator.prototype, 'getBattery', undefined);
    }
    if (C.referrer) {
      const add = () => {
        const m = document.createElement('meta');
        m.name = 'referrer'; m.content = 'strict-origin-when-cross-origin';      // other sites see the site name, never the page
        (document.head || document.documentElement).appendChild(m);
      };
      if (document.documentElement) add();
      else new MutationObserver((_, o) => { if (document.documentElement) { o.disconnect(); add(); } }).observe(document, { childList: true });
    }
  } catch (e) {}
})();