import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-privacy',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="wrap-narrow page prose">
      <p class="label">Privacy notice · last updated 22 December 2026</p>
      <h1>Privacy</h1>
      <p>LomStack Menu is run by LomStack, a design and software studio in Tbilisi, Georgia. Contact: <a href="mailto:hello@lomstack.com">hello@lomstack.com</a>.</p>
      <h2>For venues using Menu</h2>
      <ul>
        <li><strong>Your uploaded file</strong> is stored to read it and to show it beside the result. It is deleted automatically after 7 days.</li>
        <li><strong>The text read from it</strong> is sent to Cloudflare Workers AI to sort dishes and prices, and kept with your menu so prices can be checked against it.</li>
        <li><strong>Your menu</strong> is kept until you delete it. Menus that are never published are deleted after 30 days.</li>
        <li>There are no accounts. Your private edit link is the only key; we store only a scrambled form of it and can't recover it.</li>
        <li>Your IP address is used in memory to limit uploads per hour. It is not stored in our database or server logs.</li>
      </ul>
      <h2>For guests reading a menu</h2>
      <ul>
        <li>Menu pages set no cookies, run no analytics and load nothing from other companies.</li>
        <li>The venue, not LomStack, is responsible for the dishes, prices and allergen information on its page.</li>
      </ul>
      <h2>Your rights</h2>
      <p>You can delete your menu and files at any time from your edit link. For anything else, write to us; we reply within five working days.</p>
    </article>
  `,
  styles: `.page { padding-block: 3rem 1rem; } h1 { font-size: var(--ls-step-3); }`,
})
export class PrivacyPage {}

@Component({
  selector: 'app-terms',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="wrap-narrow page prose">
      <p class="label">Terms · last updated 22 December 2026</p>
      <h1>Terms of use</h1>
      <ul>
        <li>Menu is a free beta with a daily limit and no guarantee of availability.</li>
        <li>Only upload menus you have the right to publish. Don't use another venue's name or menu.</li>
        <li>You check and approve every line before publishing, and you are responsible for the prices, allergens and dietary information on your page.</li>
        <li>Menu pages may contain only menu information: no links, advertising or unrelated content.</li>
        <li>We may take down a page that is reported and breaks these terms, and we may remove menus to keep the service running.</li>
        <li>The Menu software is open source under AGPL-3.0. The LomStack name, logo and design are not covered by that licence.</li>
      </ul>
    </article>
  `,
  styles: `.page { padding-block: 3rem 1rem; } h1 { font-size: var(--ls-step-3); }`,
})
export class TermsPage {}
