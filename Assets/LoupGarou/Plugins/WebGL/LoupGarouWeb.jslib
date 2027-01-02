// Ce que Unity ne sait pas faire seul dans Safari sur iPhone. Appelé par Ecran/PageWeb.cs.
mergeInto(LibraryManager.library, {
  $LG: {
    champs: {},
    masquages: 0,
    cacheDepuis: 0,
    absence: 0,
    veille: { voulue: false, verrou: null, demande: false, refusee: false, video: null },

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

    // Position et taille en fractions de l'image Unity.
    placer: function (e, x, y, l, h) {
      var c = LG.canvas().getBoundingClientRect();
      e.style.left = (c.left + x * c.width) + 'px';
      e.style.top = (c.top + y * c.height) + 'px';
      e.style.width = (l * c.width) + 'px';
      e.style.height = (h * c.height) + 'px';
      e.style.display = 'block';
    },

    // À appeler pendant un toucher. fini(true) si le texte est dans le presse-papiers.
    copier: function (texte, fini) {
      // Ancienne méthode d'abord : elle marche aussi quand le jeu est dans un cadre, comme sur Unity Play.
      var e = document.createElement('input');
      e.value = texte;
      e.readOnly = true; // sans clavier
      e.style.cssText = 'position:fixed;left:0;top:0;opacity:0;font-size:16px';
      document.body.appendChild(e);
      e.focus();
      e.setSelectionRange(0, texte.length);
      var ok = false;
      try { ok = document.execCommand('copy'); } catch (x) { }
      document.body.removeChild(e);
      if (ok || !navigator.clipboard) return fini(ok);
      navigator.clipboard.writeText(texte).then(function () { fini(true); }, function () { fini(false); });
    },

    majVeille: function () {
      var v = LG.veille;
      if (!v.voulue) {
        if (v.verrou) v.verrou.release();
        v.verrou = null;
        if (v.video) v.video.pause();
        return;
      }
      if (document.hidden) return;
      if (!navigator.wakeLock || v.refusee) LG.jouerVideo();
      if (!navigator.wakeLock || v.verrou || v.demande) return;
      v.demande = true;
      navigator.wakeLock.request('screen').then(function (verrou) {
        v.demande = false;
        v.refusee = false;
        if (v.video) v.video.pause();
        v.verrou = verrou;
        verrou.addEventListener('release', function () { if (v.verrou === verrou) v.verrou = null; });
        if (!v.voulue) LG.majVeille();
      }, function () {
        v.demande = false;
        v.refusee = true;
        if (v.voulue && !document.hidden) LG.jouerVideo();
      });
    },

    // Unity Play affiche le jeu dans un cadre qui n'a pas le droit de garder l'écran allumé. Une vidéo en lecture le
    // garde allumé aussi : celle-ci est noire et silencieuse. Il lui faut une piste de son, sans « muted » ni « loop »,
    // sinon Safari laisse l'écran s'éteindre. La première lecture doit partir d'un toucher.
    jouerVideo: function () {
      var v = LG.veille;
      if (!v.video) {
        // « ambient » : la musique que le joueur écoute n'est pas coupée.
        try { if (navigator.audioSession) navigator.audioSession.type = 'ambient'; } catch (x) { }
        var e = v.video = document.createElement('video');
        e.setAttribute('playsinline', '');
        e.setAttribute('aria-hidden', 'true');
        e.disableRemotePlayback = true;
        e.style.cssText = 'position:fixed;left:0;top:0;width:1px;height:1px;opacity:0.01;pointer-events:none;z-index:-1';
        e.addEventListener('timeupdate', function () { if (e.currentTime > 50) e.currentTime = 0; });
        e.src = LG.videoNoire;
        document.body.appendChild(e);
      }
      if (!v.video.paused) return;
      var lecture = v.video.play();
      if (lecture) lecture.catch(function () { });
    },

    // 60 secondes, image noire de 32 pixels, son vide.
    videoNoire: 'data:video/mp4;base64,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AAAAAQAAABgAAAAIAAAAAQAAABwAAAAHAAAAAQAAAB0AAAAIAAAAAQAAACEAAAAHAAAAAQAAACIAAAAIAAAAAQAAACcAAAAHAAAAAQAAACgAAAAIAAAAAQAAACwAAAAHAAAAAQAAAC0AAAAIAAAAAQAAADEAAAAHAAAAAQAAADIAAAAMAAAAAQAAADMAAAAEAAAAAQAAADQAAAAIAAAAAQAAADcAAAAHAAAAAQAAADgAAAAIAAAAAQAAADwAAAAHAAAAAQAAAD0AAAAIAAAAAQAAB2xzdHN6AAAAAAAAAAAAAAHWAAAAFQAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAABUAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAEAAAABAAAAAQAAAAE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IAcBGCAHARggBwAAABBliIIBf///w9FAAFXnyddeARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmjgL+WABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmlQC/lgBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmmAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmoAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmqAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGawBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGa4BfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGbABfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGbIBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAAEGWIhAX///8PRQABV58nXXgBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmjgL+WABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaVAL+WAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaYBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGagBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaoBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGawBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZrgF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZsAF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZsgF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAQZYiCAX///8PRQABV58nXXgEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaOAv5YAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZpUAv5YARggBwEYIAcBGCAHARggBwEYIAfeAgBMYXZjNjAuMzEuMTAyAAIwQA4BGCAHARggBwAAAAZBmmAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmoAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmqAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmsAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmuAX8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGbABfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGbIBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAAEGWIhAX///8PRQABV58nXXgBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmjgL+WABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmlQC/lgBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaYBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGagBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaoBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGawBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGa4BfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZsAF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGbIBfywAEYIAcBGCAHARggBwEYIAcAAAAQZYiCAX///8PRQABV58nXXgEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaOAv5YAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaVAL+WAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHAAAABkGaYBfywAEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZqAF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZqgF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZrAF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZrgF/LAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwEYIAcAAAAGQZsAFvLAARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBwAAAAZBmyAV8sABGCAHARggBwEYIAcBGCAHARggBwEYIAcBGCAHARggBw=='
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
      if (document.hidden) {
        LG.masquages++;
        LG.cacheDepuis = Date.now();
        return;
      }
      if (LG.cacheDepuis) LG.absence = Math.max(0.1, (Date.now() - LG.cacheDepuis) / 1000);
      LG.cacheDepuis = 0;
      LG.majVeille();
    });
    // Safari n'accepte ces demandes que lorsque le doigt se lève, pas quand il se pose.
    ['touchend', 'click'].forEach(function (t) {
      document.addEventListener(t, function () { LG.majVeille(); }, true);
    });
    // Unity retient les touchers sur son image : sans ceci, le clavier resterait ouvert.
    ['touchstart', 'mousedown'].forEach(function (t) {
      document.addEventListener(t, function (ev) {
        var actif = document.activeElement;
        for (var nom in LG.champs) if (LG.champs[nom] === actif && ev.target !== actif) actif.blur();
      }, true);
    });
  },

  LG_Densite: function () { return window.devicePixelRatio || 1; },

  LG_Tactile: function () { return navigator.maxTouchPoints > 0 || 'ontouchstart' in window ? 1 : 0; },

  LG_Masquages: function () { return LG.masquages; },

  // Durée en secondes de l'absence qui vient de finir, une seule fois ; 0 sinon.
  LG_Absence: function () {
    var duree = LG.absence;
    LG.absence = 0;
    return duree;
  },

  LG_GarderAllume: function (oui) {
    LG.veille.voulue = !!oui;
    LG.majVeille();
  },

  // Un bouton invisible posé sur l'icône « copier ». Renvoie 1 juste après une copie, 2 après un échec, 0 sinon.
  LG_CopierPlacer: function (nomPtr, textePtr, x, y, l, h) {
    var nom = UTF8ToString(nomPtr), e = LG.champs[nom];
    if (!e) {
      e = LG.champs[nom] = document.createElement('button');
      e.type = 'button';
      e.setAttribute('aria-label', nom);
      e.style.cssText = 'position:fixed;margin:0;padding:0;border:0;background:transparent;display:none;z-index:10';
      e.addEventListener('click', function () {
        LG.copier(e.lgTexte, function (ok) { e.lgResultat = ok ? 1 : 2; });
      });
      document.body.appendChild(e);
    }
    e.lgTexte = UTF8ToString(textePtr);
    LG.placer(e, x, y, l, h);
    var resultat = e.lgResultat || 0;
    e.lgResultat = 0;
    return resultat;
  },

  // Renvoie 1 si le joueur vient d'écrire.
  LG_ChampPlacer: function (nomPtr, valeurPtr, max, majuscules, x, y, l, h) {
    var nom = UTF8ToString(nomPtr), valeur = UTF8ToString(valeurPtr);
    var e = LG.champs[nom] || (LG.champs[nom] = LG.creer(nom, majuscules));
    e.maxLength = max;
    LG.placer(e, x, y, l, h);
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

  // Gardé par le navigateur même si la page est fermée, ou seulement dans cet onglet (onglet = 1). Renvoie 1 si c'est fait, 0 s'il refuse.
  LG_Garder: function (clePtr, valeurPtr, onglet) {
    try {
      var lieu = onglet ? window.sessionStorage : window.localStorage;
      var cle = UTF8ToString(clePtr), valeur = UTF8ToString(valeurPtr);
      if (valeur) lieu.setItem(cle, valeur);
      else lieu.removeItem(cle);
      return 1;
    } catch (e) { return 0; }
  },

  LG_Relire: function (clePtr, onglet) {
    var valeur = '';
    try { valeur = (onglet ? window.sessionStorage : window.localStorage).getItem(UTF8ToString(clePtr)) || ''; } catch (e) { }
    var taille = lengthBytesUTF8(valeur) + 1;
    var tampon = _malloc(taille);
    stringToUTF8(valeur, tampon, taille);
    return tampon; // libéré par Unity
  },

  LG_Relire__deps: ['malloc'],
  $LG__deps: ['malloc'],
  LG_Demarrer__deps: ['$LG'],
  LG_Masquages__deps: ['$LG'],
  LG_Absence__deps: ['$LG'],
  LG_GarderAllume__deps: ['$LG'],
  LG_ChampPlacer__deps: ['$LG'],
  LG_CopierPlacer__deps: ['$LG'],
  LG_ChampLire__deps: ['$LG'],
  LG_ChampCacher__deps: ['$LG']
});
