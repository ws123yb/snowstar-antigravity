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
        local=root/'dist/Preview/index.html'
        page.goto((local if local.exists() else root/'preview.html').as_uri())
        pet=page.locator('.pet')
        def wait(pose):
            page.wait_for_selector('.pet[data-pose="'+pose+'"]',timeout=4000)
        def center(element):
            rect=element.bounding_box()
            return rect['x']+rect['width']/2,rect['y']+rect['height']/2
        wait('walk')
        page.screenshot(path=out/f'preview{width}.png')
        for mode in ['mist','sage','petal','snowstar','fjord','pine','iris','linen']:
            page.locator('#palette').click()
            page.locator('[data-mode="'+mode+'"]').click()
            assert page.locator('body').get_attribute('data-look')==mode
            assert pet.is_visible()
        if local.exists():
            for who,mode in [('deepseek','mist'),('claude','snowstar'),('gpt','iris'),('snowstar','linen')]:
                page.locator('#palette').click()
                page.locator('[data-mode="'+mode+'"]').click()
                page.locator('[data-role="'+who+'"]').click()
                page.wait_for_selector('.pet[data-character="'+who+'"]')
                page.wait_for_timeout(300)
                assert page.evaluate("guest ? guest.naturalWidth===1536 && guest.naturalHeight===2288 : sprites.every(img=>img.complete)")
                page.screenshot(path=out/f'{who}{width}.png')
        entry=page.locator('#effort-entry')
        assert entry.is_visible()
        entry.click()
        slider=page.locator('#effort')
        if width<640:
            assert page.locator('#reason').bounding_box()['y']>page.locator('#model').bounding_box()['y']
        assert abs(page.locator('#reason').bounding_box()['width']-304)<1
        assert slider.bounding_box()['height']==28
        assert page.locator('.ag-cs-codex-knob').bounding_box()['width']==28
        assert page.locator('.ag-cs-codex-star').count()==22
        slider.press('Home')
        sx,sy=center(slider)
        half=slider.bounding_box()['width']/2-14
        page.mouse.move(sx-half,sy)
        page.mouse.down()
        page.mouse.move(sx+half/3,sy,steps=12)
        assert page.locator('#model span').text_content()=='Low'
        page.wait_for_timeout(340)
        assert page.locator('.ag-cs-codex-value').text_content()=='High'
        page.mouse.up()
        assert slider.get_attribute('aria-valuenow')=='2'
        assert page.locator('#model span').text_content()=='High'
        page.wait_for_timeout(200)
        page.screenshot(path=out/f'effort{width}.png')
        slider.press('ArrowRight')
        assert page.locator('#model span').text_content()=='XHigh'
        for n,label in enumerate(['Low','Medium','High','XHigh']):
            page.mouse.click(sx+half*(n*2/3-1),sy)
            assert slider.get_attribute('aria-valuenow')==str(n)
            assert page.locator('.ag-cs-codex-value').text_content()==label
            assert page.locator('#model span').text_content()==label
            page.wait_for_timeout(380)
            assert page.locator('#reason').get_attribute('data-energy')==('1' if n>1 else '0')
            knob_x,_=center(page.locator('.ag-cs-codex-knob'))
            assert abs(knob_x-(sx+half*(n*2/3-1)))<1
        dot=page.locator('.ag-cs-codex-star').first
        before=dot.bounding_box()['x']
        page.wait_for_timeout(190)
        assert abs(dot.bounding_box()['x']-before)>5
        assert page.locator('.ag-cs-codex-star-dot').first.evaluate('el=>getComputedStyle(el).opacity')=='1'
        page.screenshot(path=out/f'apex{width}.png')
        page.keyboard.press('Escape')
        page.mouse.click(*center(page.locator('#star')),button='right')
        assert slider.is_visible()
        page.keyboard.press('Escape')
        page.locator('#model').click()
        assert slider.is_visible()
        page.keyboard.press('Escape')
        page.reload()
        assert slider.get_attribute('aria-valuenow')=='3'
        page.locator('#send').click()
        wait('read')
        assert page.locator('.local').text_content()=='XHigh · 模拟思考中'
        wait('jump')
        assert page.locator('.local').text_content()=='本地模拟'
        wait('walk')
        if local.exists():
            page.locator('[popovertarget=settings]').click()
            page.locator('#size').press('Home')
            small=pet.bounding_box()['width']
            page.locator('#size').press('End')
            assert pet.bounding_box()['width']>small*2
            page.locator('#size').press('Home')
            for _ in range(8): page.locator('#size').press('ArrowRight')
            page.locator('#quiet').check()
            wait('read')
            page.locator('#quiet').uncheck()
            page.keyboard.press('Escape')
            wait('walk')
        text=page.locator('textarea')
        text.focus()
        px,py=center(pet)
        page.mouse.click(px,py)
        wait('jump')
        assert page.evaluate('document.activeElement === document.querySelector("textarea")')
        page.wait_for_timeout(1100)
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
        print('OK',width,'effort drag / keyboard / click / reload / local demo, size, walk, click, focus, nap, multiline, drag, pat, chase, offline')
        page.close()
    browser.close()
