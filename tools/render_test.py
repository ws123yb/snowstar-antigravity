"""Optional browser checks. Requires Playwright for Python and Chromium."""
from pathlib import Path
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
with sync_playwright() as pw:
    browser = pw.chromium.launch()
    external = []
    for setting in ['no-preference', 'reduce']:
        page = browser.new_page(reduced_motion=setting)
        page.on('request', lambda r: external.append(r.url) if r.url.startswith('http') else None)
        page.goto((ROOT/'preview.html').as_uri())
        page.evaluate('Promise.all(Array.from(document.images, i=>i.decode()))')
        for width, height in [(380,640),(640,480),(1280,800)]:
            page.set_viewport_size(dict(width=width,height=height))
            for scene, visible in [('chat',['sky','runner']),('start',['home'])]:
                page.locator('label:has(#'+scene+')').click()
                assert page.locator('img:visible, object:visible').evaluate_all('els=>els.map(i=>i.className)') == visible
                page.wait_for_timeout(170)
                before = page.screenshot()
                page.wait_for_timeout(320)
                after = page.screenshot()
                assert (before==after) == (setting=='reduce'), (width, scene, setting)
                assert page.evaluate('document.body.scrollWidth <= innerWidth')
                print('OK',setting,width,height,scene)
        page.close()
    assert not external, external
    browser.close()
