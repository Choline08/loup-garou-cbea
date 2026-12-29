// Ce que Unity ne sait pas faire seul dans Safari sur iPhone. Appelé par Ecran/PageWeb.cs.
mergeInto(LibraryManager.library, {
  $LG: {
    champs: {},
    masquages: 0,
    veille: { voulue: false, verrou: null, demande: false },

    canvas: function () {
      return document.querySelector('#unity-canvas') || document.querySelector('canvas');
    },

    // Un vrai champ de page, posé sur le champ dessiné par Unity : c'est lui que le doigt touche,
    // donc Safari ouvre le clavier. Il est invisible tant qu'on n'écrit pas dedans.
    creer: function (nom, majuscules) {
      var e = document.createElement('input');
      e.type = 'text';
      e.autocomplete = 'off';
      e.spellcheck = false;
      e.setAttribute('autocorrect', 'off');
      e.setAttribute('autocapitalize', majuscules ? 'characters' : 'words');
      e.setAttribute('enterkeyhint', 'done');
      e.setAttribute('aria-label', nom);
      // 16 px au moins, sinon Safari agrandit la page quand on touche le champ.
      e.style.cssText = 'position:fixed;box-sizing:border-box;margin:0;padding:0 8px;border:2px solid #c8551b;' +
        'border-radius:0;background:#f6ecd6;color:#1b1613;font:20px sans-serif;opacity:0;display:none;z-index:10';
      e.addEventListener('focus', function () { e.style.opacity = 1; });
      e.addEventListener('blur', function () { e.style.opacity = 0; });
      e.addEventListener('input', function () { e.lgChange = true; });
      e.addEventListener('keydown', function (ev) {
        ev.stopPropagation();
        if (ev.key === 'Enter') e.blur();
      });
      ['keyup', 'keypress'].forEach(function (t) {
        e.addEventListener(t, function (ev) { ev.stopPropagation(); });
      });
      document.body.appendChild(e);
      return e;
    },

    majVeille: function () {
      var v = LG.veille;
      if (!navigator.wakeLock) return;
      if (!v.voulue) {
        if (v.verrou) v.verrou.release();
        v.verrou = null;
        return;
      }
      if (v.verrou || v.demande || document.hidden) return;
      v.demande = true;
      navigator.wakeLock.request('screen').then(function (verrou) {
        v.demande = false;
        v.verrou = verrou;
        verrou.addEventListener('release', function () { if (v.verrou === verrou) v.verrou = null; });
        if (!v.voulue) LG.majVeille();
      }, function () { v.demande = false; });
    }
  },

  LG_Demarrer: function () {
    // Dans Safari, un doigt posé sur l'image sélectionnait toute la page. La règle doit porter sur la
    // page entière, pas seulement sur l'image ; les champs du code et du pseudo restent modifiables.
    var style = document.createElement('style');
    style.textContent =
      'html,body,body *{-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;' +
      '-webkit-tap-highlight-color:transparent;touch-action:manipulation}' +
      'body input{-webkit-user-select:text;user-select:text}';
    document.head.appendChild(style);
    var estChamp = function (e) { return !!e && e.tagName === 'INPUT'; };
    ['selectstart', 'contextmenu', 'dragstart'].forEach(function (t) {
      document.addEventListener(t, function (ev) { if (!estChamp(ev.target)) ev.preventDefault(); }, true);
    });
    // En dernier recours, une sélection apparue quand même est retirée aussitôt.
    document.addEventListener('selectionchange', function () {
      if (estChamp(document.activeElement)) return;
      var s = window.getSelection();
      if (s && s.rangeCount > 0 && !s.isCollapsed) s.removeAllRanges();
    });

    document.addEventListener('visibilitychange', function () {
      if (document.hidden) LG.masquages++;
      else LG.majVeille();
    });
    // Unity retient les touchers sur son image : sans ceci, le clavier resterait ouvert.
    ['touchstart', 'mousedown'].forEach(function (t) {
      document.addEventListener(t, function (ev) {
        var actif = document.activeElement;
        for (var nom in LG.champs) if (LG.champs[nom] === actif && ev.target !== actif) actif.blur();
        LG.majVeille();
      }, true);
    });
  },

  LG_Densite: function () { return window.devicePixelRatio || 1; },

  LG_Tactile: function () { return navigator.maxTouchPoints > 0 || 'ontouchstart' in window ? 1 : 0; },

  LG_Masquages: function () { return LG.masquages; },

  LG_GarderAllume: function (oui) {
    LG.veille.voulue = !!oui;
    LG.majVeille();
  },

  // Position et taille en fractions de l'image Unity. Renvoie 1 si le joueur vient d'écrire.
  LG_ChampPlacer: function (nomPtr, valeurPtr, max, majuscules, x, y, l, h) {
    var nom = UTF8ToString(nomPtr), valeur = UTF8ToString(valeurPtr);
    var e = LG.champs[nom] || (LG.champs[nom] = LG.creer(nom, majuscules));
    var c = LG.canvas().getBoundingClientRect();
    e.maxLength = max;
    e.style.left = (c.left + x * c.width) + 'px';
    e.style.top = (c.top + y * c.height) + 'px';
    e.style.width = (l * c.width) + 'px';
    e.style.height = (h * c.height) + 'px';
    e.style.display = 'block';
    if (e.lgChange) return 1;
    if (e.value !== valeur) e.value = valeur;
    return 0;
  },

  LG_ChampLire: function (nomPtr) {
    var e = LG.champs[UTF8ToString(nomPtr)];
    e.lgChange = false;
    var taille = lengthBytesUTF8(e.value) + 1;
    var tampon = _malloc(taille);
    stringToUTF8(e.value, tampon, taille);
    return tampon; // libéré par Unity
  },

  LG_ChampCacher: function (nomPtr) {
    var e = LG.champs[UTF8ToString(nomPtr)];
    if (!e || e.style.display === 'none') return;
    e.blur();
    e.style.display = 'none';
  },

  $LG__deps: ['malloc'],
  LG_Demarrer__deps: ['$LG'],
  LG_Masquages__deps: ['$LG'],
  LG_GarderAllume__deps: ['$LG'],
  LG_ChampPlacer__deps: ['$LG'],
  LG_ChampLire__deps: ['$LG'],
  LG_ChampCacher__deps: ['$LG']
});
