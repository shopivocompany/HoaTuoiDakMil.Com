// Hiệu ứng trang công khai (không dùng thư viện ngoài)
(function () {
    'use strict';
    var $ = function (s, r) { return (r || document).querySelector(s); };
    var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

    function toast(msg) {
        var t = $('#toast'); if (!t) return;
        t.textContent = msg; t.classList.add('show');
        clearTimeout(t._h); t._h = setTimeout(function () { t.classList.remove('show'); }, 3200);
    }

    function copy(text, done) {
        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text).then(done, function () { fallback(); });
        } else fallback();
        function fallback() {
            var ta = document.createElement('textarea'); ta.value = text; ta.style.position = 'fixed'; ta.style.opacity = '0';
            document.body.appendChild(ta); ta.select();
            try { document.execCommand('copy'); done(); } catch (e) { }
            document.body.removeChild(ta);
        }
    }

    // Đo lượt bấm Zalo / Gọi / Messenger trên Google Analytics 4 (nếu đã gắn mã)
    function track(name) { if (typeof window.gtag === 'function') window.gtag('event', 'contact_click', { method: name, page_path: location.pathname }); }

    // Menu điện thoại
    var mb = $('[data-toggle-menu]');
    var nav = $('#nav'), backdrop = null;
    function setMenu(open) {
        if (!nav) return;
        nav.classList.toggle('open', open);
        document.body.classList.toggle('menu-open', open);
        if (mb) mb.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (open && !backdrop) {
            backdrop = document.createElement('div'); backdrop.className = 'nav-backdrop';
            backdrop.addEventListener('click', function () { setMenu(false); });
            nav.parentNode.insertBefore(backdrop, nav);   // cùng lớp với đầu trang (đầu trang ghim có lớp chồng riêng)
        } else if (!open && backdrop) { backdrop.remove(); backdrop = null; }
    }
    if (mb) mb.addEventListener('click', function () { setMenu(!nav.classList.contains('open')); });
    $$('[data-close-menu]').forEach(function (b) { b.addEventListener('click', function () { setMenu(false); }); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') setMenu(false); });
    // Mục có menu con (Kiểu dáng, Màu sắc): nút mũi tên để mở/đóng danh sách con trên điện thoại
    $$('#nav .dropdown').forEach(function (d) {
        var t = document.createElement('button');
        t.type = 'button'; t.className = 'dd-toggle'; t.setAttribute('aria-label', 'Mở danh sách con'); t.innerHTML = '&#9662;';
        t.addEventListener('click', function () { d.classList.toggle('open'); });
        d.insertBefore(t, d.querySelector('.dropdown-menu'));
        if (d.querySelector('a.active')) d.classList.add('open');
    });
    var fb = $('[data-toggle-filters]');
    if (fb) fb.addEventListener('click', function () { $('#filters').classList.toggle('open'); });

    // Chọn sắp xếp
    var sort = $('[data-sort]');
    if (sort) sort.addEventListener('change', function () { location.href = sort.value; });

    // Ảnh trình chiếu
    var slider = $('[data-slider]');
    if (slider) {
        var slides = $$('.slide', slider), dots = $$('.sl-dots button', slider), cur = 0, timer;
        var go = function (i) {
            slides[cur].classList.remove('active'); if (dots[cur]) dots[cur].classList.remove('active');
            cur = (i + slides.length) % slides.length;
            slides[cur].classList.add('active'); if (dots[cur]) dots[cur].classList.add('active');
        };
        var auto = function () { clearInterval(timer); if (slides.length > 1) timer = setInterval(function () { go(cur + 1); }, 5000); };
        var p = $('.sl-prev', slider), n = $('.sl-next', slider);
        if (p) p.addEventListener('click', function () { go(cur - 1); auto(); });
        if (n) n.addEventListener('click', function () { go(cur + 1); auto(); });
        dots.forEach(function (d, i) { d.addEventListener('click', function () { go(i); auto(); }); });
        // vuốt trên điện thoại
        var x0 = null;
        slider.addEventListener('touchstart', function (e) { x0 = e.touches[0].clientX; }, { passive: true });
        slider.addEventListener('touchend', function (e) { if (x0 === null) return; var dx = e.changedTouches[0].clientX - x0; if (Math.abs(dx) > 40) { go(cur + (dx < 0 ? 1 : -1)); auto(); } x0 = null; });
        auto();
    }

    // Phóng to ảnh sản phẩm
    $$('[data-lightbox]').forEach(function (a) {
        a.addEventListener('click', function (e) {
            e.preventDefault();
            var box = document.createElement('div'); box.className = 'lightbox';
            var img = document.createElement('img'); img.src = a.getAttribute('href'); img.alt = '';
            box.appendChild(img); document.body.appendChild(box);
            var close = function () { box.remove(); document.removeEventListener('keydown', esc); };
            var esc = function (ev) { if (ev.key === 'Escape') close(); };
            box.addEventListener('click', close); document.addEventListener('keydown', esc);
        });
    });

    // Sao chép (mã sản phẩm, link)
    $$('[data-copy]').forEach(function (el) {
        el.addEventListener('click', function () { copy(el.getAttribute('data-copy'), function () { toast('Đã sao chép: ' + el.getAttribute('data-copy')); }); });
    });

    // Đặt qua Zalo: Zalo không cho điền sẵn tin nhắn -> chép sẵn nội dung đặt hàng, khách chỉ cần dán
    $$('[data-order-zalo]').forEach(function (a) {
        a.addEventListener('click', function () {
            var text = a.getAttribute('data-text');
            copy(text, function () { toast('Đã chép nội dung đặt hoa. Mở Zalo rồi DÁN vào khung chat nhé!'); });
        });
    });

    // Chia sẻ qua ứng dụng trên điện thoại (Zalo, Messenger...)
    $$('[data-share]').forEach(function (b) {
        b.addEventListener('click', function () {
            var url = b.getAttribute('data-url'), title = b.getAttribute('data-title');
            if (navigator.share) navigator.share({ title: title, url: url }).catch(function () { });
            else copy(url, function () { toast('Đã sao chép link, dán vào Zalo để chia sẻ'); });
        });
    });

    // Nhiều người hỗ trợ Zalo -> bấm nút nổi hiện danh sách chọn người
    var zl = $('#zalo-list'), fz = $('.fc-zalo');
    if (zl && fz) {
        fz.addEventListener('click', function (e) {
            e.preventDefault();
            var wrap = document.createElement('div'); wrap.className = 'zalo-pick';
            wrap.innerHTML = '<div class="zalo-pick-in"><h3>Chọn người hỗ trợ qua Zalo</h3></div>';
            wrap.firstChild.appendChild(zl.content.cloneNode(true));
            wrap.addEventListener('click', function (ev) { if (ev.target === wrap || ev.target.closest('a')) setTimeout(function () { wrap.remove(); }, 50); });
            document.body.appendChild(wrap);
        });
    }

    $$('[data-track]').forEach(function (a) { a.addEventListener('click', function () { track(a.getAttribute('data-track')); }); });

    // Số điện thoại: điện thoại di động bấm là GỌI; máy tính không gọi được nên bấm là SAO CHÉP số
    // (khách dán sang Zalo PC / điện thoại). Áp dụng cho mọi link tel: kể cả nút nổi và hộp chọn người hỗ trợ.
    var canCall = /Android|iPhone|iPod|Windows Phone|Mobile|Opera Mini|IEMobile/i.test(navigator.userAgent)
        || (window.matchMedia && matchMedia('(pointer: coarse)').matches && Math.min(screen.width, screen.height) < 820);
    function prettyPhone(d) { return d.length === 10 ? d.replace(/(\d{4})(\d{3})(\d{3})/, '$1 $2 $3') : d; }
    if (!canCall) {
        document.documentElement.classList.add('no-call');
        $$('a[href^="tel:"]').forEach(function (a) { a.title = 'Bấm để sao chép số điện thoại'; });
        document.addEventListener('click', function (e) {
            var a = e.target.closest && e.target.closest('a[href^="tel:"]');
            if (!a) return;
            e.preventDefault();
            var digits = a.getAttribute('href').slice(4).replace(/[^0-9+]/g, '');
            var num = prettyPhone(digits);
            copy(num, function () { toast('Đã sao chép số ' + num + ' — dán vào Zalo hoặc điện thoại để liên hệ'); });
        });
    }

    // Khung Fanpage: chỉ tải khi cuộn tới (không làm chậm trang)
    var fbBox = $('[data-fb-page]');
    if (fbBox && 'IntersectionObserver' in window) {
        var io = new IntersectionObserver(function (es) {
            if (!es[0].isIntersecting) return;
            io.disconnect();
            var w = Math.min(340, fbBox.clientWidth || 340);
            var src = 'https://www.facebook.com/plugins/page.php?href=' + encodeURIComponent(fbBox.getAttribute('data-fb-page')) +
                '&tabs=timeline&width=' + w + '&height=320&small_header=true&adapt_container_width=true&hide_cover=false&show_facepile=true&locale=vi_VN';
            fbBox.innerHTML = '<iframe src="' + src + '" width="' + w + '" height="320" style="border:none;overflow:hidden" scrolling="no" allowfullscreen="true" loading="lazy" title="Fanpage Facebook"></iframe>';
        }, { rootMargin: '200px' });
        io.observe(fbBox);
    }
})();
