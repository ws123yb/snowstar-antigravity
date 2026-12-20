"""Exercise the local demo with real pointer actions. Playwright + Chromium."""
from pathlib import Path
from playwright.sync_api import sync_playwright

root = Path(__file__).resolve().parents[1]
out = root / '.work'
out.mkdir(exist_ok=True)
with sync_playwright() as pw:
    browser = pw.chromium.launch()
    for width,height in [(420,680),(850,636),(1280,790)]:
        page = browser.new_page(viewport={'width':width,'height':height})
        errors=[]
        page.on('pageerror',lambda exc: errors.append(str(exc)))
        page.on('request',lambda r: errors.append(r.url) if r.url.startswith('http') else None)
        page.goto((root / 'preview.html').as_uri())
        pet=page.locator('.pet')
        def wait(pose):
            page.wait_for_selector('.pet[data-pose="'+pose+'"]',timeout=2800)
        def center(element):
            rect=element.bounding_box()
            return rect['x']+rect['width']/2,rect['y']+rect['height']/2
        wait('walk')
        page.screenshot(path=out/f'preview{width}.png')
        for mode in ['night','sky','paper']:
            page.locator('[data-mode="'+mode+'"]').click()
            assert page.locator('.sky').is_visible()==(mode=='sky')
            assert page.locator('.pet').is_visible()
        text=page.locator('textarea')
        text.focus()
        px,py=center(pet)
        page.mouse.click(px,py)
        wait('jump')
        assert page.evaluate('document.activeElement === document.querySelector("textarea")')
        page.wait_for_timeout(1050)
        px,py=center(pet)
        page.mouse.click(px,py,button='right')
        wait('nap')
        px,py=center(pet)
        oldtop=pet.bounding_box()['y']
        text.fill('Line 1\nLine 2\nLine 3\nLine 4')
        page.wait_for_timeout(100)
        assert pet.bounding_box()['y'] < oldtop-30
        assert abs(pet.bounding_box()['y']+pet.bounding_box()['height'] - page.locator('main').bounding_box()['y']) < 1.5
        px,py=center(pet)
        page.mouse.move(px,py)
        page.mouse.down()
        page.mouse.move(px+width*.21,py,steps=8)
        page.mouse.up()
        wait('idle')
        assert center(pet)[0]>px+width*.08
        x,y=center(pet)
        page.mouse.move(x+12,y-15)
        page.mouse.move(x-12,y-15,steps=4)
        wait('happy')
        page.mouse.click(*center(page.locator('#star')))
        wait('run')
        assert not errors,errors
        print('OK',width,'walk, click, focus, nap, multiline, drag, pat, chase, offline')
        page.close()
    browser.close()
