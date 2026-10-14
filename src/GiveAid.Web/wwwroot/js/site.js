/* Give-AID front-end behaviour: scroll reveal, counters, back-to-top, card formatting, donation widget. */
(function () {
  'use strict';

  // ---- jQuery unobtrusive adapter for [MustBeTrue] ----
  if (window.jQuery && jQuery.validator && jQuery.validator.unobtrusive) {
    jQuery.validator.addMethod('mustbetrue', function (value, element) { return element.checked; });
    jQuery.validator.unobtrusive.adapters.addBool('mustbetrue');
  }


  // ---- Scroll reveal ----
  var reveals = document.querySelectorAll('.reveal');
  if ('IntersectionObserver' in window) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (e) { if (e.isIntersecting) { e.target.classList.add('in'); io.unobserve(e.target); } });
    }, { threshold: 0.12 });
    reveals.forEach(function (el) { io.observe(el); });
  } else { reveals.forEach(function (el) { el.classList.add('in'); }); }

  // ---- Animated counters: <span data-count="1234" data-prefix="Rs. "> ----
  function animate(el) {
    var target = parseFloat(el.getAttribute('data-count')) || 0;
    var prefix = el.getAttribute('data-prefix') || '';
    var dur = 1400, start = null;
    function step(ts) {
      if (!start) start = ts;
      var p = Math.min((ts - start) / dur, 1);
      var val = Math.floor(target * (1 - Math.pow(1 - p, 3)));
      el.textContent = prefix + val.toLocaleString('en-US');
      if (p < 1) requestAnimationFrame(step);
    }
    requestAnimationFrame(step);
  }
  var counters = document.querySelectorAll('[data-count]');
  if ('IntersectionObserver' in window) {
    var co = new IntersectionObserver(function (entries) {
      entries.forEach(function (e) { if (e.isIntersecting) { animate(e.target); co.unobserve(e.target); } });
    }, { threshold: 0.4 });
    counters.forEach(function (el) { co.observe(el); });
  } else { counters.forEach(animate); }

  // ---- Slim sticky header on scroll ----
  var header = document.getElementById('siteHeader');
  if (header) {
    var onScroll = function () { header.classList.toggle('scrolled', window.scrollY > 40); };
    window.addEventListener('scroll', onScroll, { passive: true }); onScroll();
  }

  // ---- Back to top ----
  var toTop = document.getElementById('toTop');
  if (toTop) {
    window.addEventListener('scroll', function () { toTop.classList.toggle('show', window.scrollY > 500); });
    toTop.addEventListener('click', function () { window.scrollTo({ top: 0, behavior: 'smooth' }); });
  }

  // ---- Auto-dismiss flash messages ----
  setTimeout(function () {
    document.querySelectorAll('.flash').forEach(function (a) {
      if (window.bootstrap) { try { bootstrap.Alert.getOrCreateInstance(a).close(); } catch (e) { } }
    });
  }, 7000);

  // ---- Confirm dialogs: <form data-confirm="Are you sure?"> ----
  document.addEventListener('submit', function (e) {
    var msg = e.target.getAttribute && e.target.getAttribute('data-confirm');
    if (msg && !window.confirm(msg)) e.preventDefault();
  });

  // ---- Donation form helpers ----
  var num = document.getElementById('CardNumber');
  var exp = document.getElementById('Expiry');
  var cvv = document.getElementById('Cvv');
  var holder = document.getElementById('CardHolderName');

  function brandOf(d) {
    if (/^4/.test(d)) return 'Visa';
    if (/^(5[1-5]|2[2-7])/.test(d)) return 'MasterCard';
    if (/^3[47]/.test(d)) return 'American Express';
    if (/^(6011|65|64[4-9])/.test(d)) return 'Discover';
    return 'Card';
  }
  function luhn(d) {
    if (d.length < 13 || d.length > 19) return false;
    var sum = 0, alt = false;
    for (var i = d.length - 1; i >= 0; i--) {
      var n = parseInt(d.charAt(i), 10);
      if (alt) { n *= 2; if (n > 9) n -= 9; }
      sum += n; alt = !alt;
    }
    return sum % 10 === 0;
  }

  if (num) {
    var preview = document.getElementById('cardPreviewNumber');
    var brandEl = document.getElementById('cardPreviewBrand');
    num.addEventListener('input', function () {
      var d = num.value.replace(/\D/g, '').slice(0, 19);
      var amex = /^3[47]/.test(d);
      num.value = (amex ? d.replace(/^(\d{0,4})(\d{0,6})(\d{0,5}).*/, function (m, a, b, c) { return [a, b, c].filter(Boolean).join(' '); })
                        : d.replace(/(\d{4})(?=\d)/g, '$1 '));
      if (preview) preview.textContent = num.value || '#### #### #### ####';
      if (brandEl) brandEl.textContent = d ? brandOf(d) : 'CARD';
      var hint = document.getElementById('cardHint');
      if (hint) {
        if (d.length >= 13) { var ok = luhn(d); hint.textContent = ok ? 'Card number looks valid' : 'Card number is not valid'; hint.className = 'small ' + (ok ? 'text-success' : 'text-danger'); }
        else { hint.textContent = ''; }
      }
      if (cvv) cvv.maxLength = amex ? 4 : 3;
    });
  }
  if (exp) {
    exp.addEventListener('input', function () {
      var d = exp.value.replace(/\D/g, '').slice(0, 4);
      exp.value = d.length > 2 ? d.slice(0, 2) + '/' + d.slice(2) : d;
      var p = document.getElementById('cardPreviewExpiry'); if (p) p.textContent = exp.value || 'MM/YY';
    });
  }
  if (cvv) cvv.addEventListener('input', function () { cvv.value = cvv.value.replace(/\D/g, ''); });
  if (holder) holder.addEventListener('input', function () {
    var p = document.getElementById('cardPreviewName'); if (p) p.textContent = holder.value.toUpperCase() || 'YOUR NAME';
  });

  // ---- Amount range <-> amount input ----
  var range = document.getElementById('AmountOptionId');
  var amount = document.getElementById('Amount');
  if (range && amount) {
    range.addEventListener('change', function () {
      var opt = range.options[range.selectedIndex];
      var min = opt.getAttribute('data-min'), max = opt.getAttribute('data-max');
      var hint = document.getElementById('amountHint');
      if (min) {
        amount.value = min;
        if (hint) hint.textContent = max ? ('Enter an amount between Rs. ' + Number(min).toLocaleString('en-US') + ' and Rs. ' + Number(max).toLocaleString('en-US')) : ('Enter Rs. ' + Number(min).toLocaleString('en-US') + ' or more');
      } else if (hint) { hint.textContent = 'Any amount from Rs. 1'; }
      updateSummary();
    });
    amount.addEventListener('input', updateSummary);
  }
  var cause = document.getElementById('CauseId');
  if (cause) cause.addEventListener('change', updateSummary);
  function updateSummary() {
    var pic = document.getElementById('causePreview');
    if (pic) {
      var src = '/images/causes/default.svg';
      if (cause && cause.selectedIndex > 0) {
        var slug = cause.options[cause.selectedIndex].text.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '');
        src = '/images/causes/' + slug + '.jpg';
      }
      pic.onerror = function () { pic.onerror = null; pic.src = '/images/causes/default.svg'; };
      pic.src = src;
    }
    var a = document.getElementById('sumAmount'), c = document.getElementById('sumCause');
    if (a && amount) a.textContent = amount.value ? 'Rs. ' + Number(amount.value).toLocaleString('en-US') : '-';
    if (c && cause) c.textContent = cause.selectedIndex > 0 ? cause.options[cause.selectedIndex].text : '-';
  }
  updateSummary();

  // ---- Gallery lightbox ----
  document.querySelectorAll('[data-lightbox]').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var img = document.getElementById('lightboxImg'), cap = document.getElementById('lightboxCap');
      if (!img) return;
      img.src = btn.getAttribute('data-src'); img.alt = btn.getAttribute('data-title') || '';
      if (cap) cap.textContent = btn.getAttribute('data-title') || '';
      bootstrap.Modal.getOrCreateInstance(document.getElementById('lightbox')).show();
    });
  });
})();
