import { Injectable, computed, signal } from '@angular/core';

export type Lang = 'en' | 'ka';

const EN = {
  'nav.how': 'How it works',
  'nav.privacy': 'Privacy',
  'nav.lang': 'ქართული',
  'beta': 'Beta',
  'footer.product': 'A LomStack product',
  'footer.line': 'Free beta with a daily limit. No accounts, no cookies, no tracking.',
  'footer.terms': 'Terms',
  'home.eyebrow': 'PDF menu → fast menu page',
  'home.title': 'Your menu, readable on any phone.',
  'home.lede': 'Upload the PDF or a photo of your menu. Our AI reads it, you check every line, and you get a fast menu page with a QR code. Nothing goes live until you approve it.',
  'home.file': 'Menu file',
  'home.fileHint': 'One PDF (up to 8 pages, 10 MB) or up to five photos.',
  'home.language': 'Language of the menu',
  'home.submit': 'Read my menu',
  'home.sending': 'Uploading…',
  'home.limit': 'Menu has read all the menus it can today. Please come back tomorrow.',
  'home.sample1': 'Open the sample menu',
  'home.sample2': 'See what the AI read from it',
  'home.privacy': 'Your file stays on our server and is deleted after 7 days. Only the text goes to the AI model.',
  'home.step1': 'Upload', 'home.step1t': 'A PDF or photos. We read the text on our own server.',
  'home.step2': 'Check', 'home.step2t': 'See the original beside every line. Doubtful prices are marked.',
  'home.step3': 'Publish', 'home.step3t': 'A fast page with a QR code, in one or two languages.',
  'lang.en': 'English', 'lang.ka': 'Georgian', 'lang.ru': 'Russian',
  'edit.save': 'Save this link: it is the only way to edit your menu. There is no account and no email.',
  'edit.copy': 'Copy edit link', 'edit.copied': 'Copied',
  'progress.title': 'Reading your menu',
  'progress.queued': 'Waiting for a free reader', 'progress.starting': 'Starting', 'progress.reading': 'Reading the file', 'progress.ocr': 'Reading the text in the image', 'progress.understanding': 'AI is sorting dishes and prices', 'progress.checking': 'Checking prices against the original', 'progress.translating': 'Translating',
  'failed.title': 'We couldn’t read this menu',
  'review.title': 'Check every line',
  'review.lede': 'The original is on the left. Fix anything that’s wrong. Lines marked in red need a look: their price isn’t in the original, or there’s no price.',
  'review.original': 'Original', 'review.page': 'Page',
  'review.section': 'Section', 'review.name': 'Dish', 'review.description': 'Description', 'review.price': 'Price (₾)',
  'review.allergens': 'Allergens', 'review.dietary': 'Labels', 'review.remove': 'Remove', 'review.addItem': 'Add a dish', 'review.addSection': 'Add a section',
  'review.save': 'Save changes', 'review.saved': 'Saved.', 'review.confirm': 'This is correct',
  'review.allergenNote': 'Allergens and labels are never filled in by the AI. Add them yourself if you want them shown.',
  'flag.price_not_in_source': 'Price not found in the original', 'flag.no_price': 'No price', 'flag.suspicious_text': 'Looks like an instruction or link, not a dish', 'flag.name_not_in_source': 'Name not found in the original', 'flag.confirmed': 'Checked by you',
  'translate.title': 'Second language', 'translate.button': 'Translate with AI', 'translate.note': 'Machine translations are labelled on your menu page until you mark them as checked.', 'translate.reviewed': 'I have checked the translation', 'translate.none': 'Translation needs the AI model, which isn’t switched on for this server.',
  'publish.title': 'Publish', 'publish.name': 'Venue name', 'publish.slug': 'Page address', 'publish.theme': 'Look', 'publish.accent': 'Accent colour', 'publish.adjusted': 'Adjusted to {color} so text stays readable.',
  'publish.confirm': 'I have checked every line, and I am responsible for the prices and allergens on this menu.', 'publish.button': 'Publish menu', 'publish.open': '{n} lines still marked',
  'done.title': 'Your menu is live', 'done.qr': 'Download QR code', 'done.unpublish': 'Take offline', 'done.delete': 'Delete everything', 'done.open': 'Open menu page',
  'deleted': 'Your menu and files have been deleted.',
  'sample.title': 'Sample: what the reader got from a made-up café menu', 'sample.note': 'This is read-only. Upload your own menu to edit.',
  'report.title': 'Report a menu page', 'report.reason': 'What is wrong?', 'report.details': 'Details (optional)', 'report.send': 'Send report', 'report.sent': 'Thank you. We look at every report within two working days.',
  'reason.wrong': 'Wrong prices or dishes', 'reason.offensive': 'Offensive content', 'reason.impersonation': 'Pretends to be a venue it isn’t', 'reason.unsafe': 'Unsafe allergen information', 'reason.other': 'Something else',
  'error.generic': 'Something went wrong. Please try again.', 'error.notfound': 'This edit link isn’t valid, or the menu was deleted.',
};

type Key = keyof typeof EN;

const KA: Record<Key, string> = {
  'nav.how': 'როგორ მუშაობს',
  'nav.privacy': 'კონფიდენციალურობა',
  'nav.lang': 'English',
  'beta': 'ბეტა',
  'footer.product': 'LomStack-ის პროდუქტი',
  'footer.line': 'უფასო ბეტა დღიური ლიმიტით. ანგარიშის, ქუქი-ფაილების და თვალთვალის გარეშე.',
  'footer.terms': 'პირობები',
  'home.eyebrow': 'PDF მენიუ → სწრაფი მენიუს გვერდი',
  'home.title': 'თქვენი მენიუ, ნებისმიერ ტელეფონზე მარტივად წასაკითხი.',
  'home.lede': 'ატვირთეთ მენიუს PDF ან ფოტო. ხელოვნური ინტელექტი წაიკითხავს, თქვენ შეამოწმებთ თითოეულ ხაზს და მიიღებთ სწრაფ მენიუს გვერდს QR კოდით. თქვენი თანხმობის გარეშე არაფერი გამოქვეყნდება.',
  'home.file': 'მენიუს ფაილი',
  'home.fileHint': 'ერთი PDF (8 გვერდამდე, 10 MB) ან ხუთამდე ფოტო.',
  'home.language': 'მენიუს ენა',
  'home.submit': 'წაიკითხე ჩემი მენიუ',
  'home.sending': 'იტვირთება…',
  'home.limit': 'დღეს მენიუმ ყველა შესაძლო მენიუ წაიკითხა. გთხოვთ, ხვალ დაბრუნდეთ.',
  'home.sample1': 'ნიმუში მენიუს ნახვა',
  'home.sample2': 'ნახეთ, რა წაიკითხა მისგან ხელოვნურმა ინტელექტმა',
  'home.privacy': 'თქვენი ფაილი ჩვენს სერვერზე რჩება და 7 დღეში იშლება. ხელოვნური ინტელექტის მოდელს მხოლოდ ტექსტი ეგზავნება.',
  'home.step1': 'ატვირთვა', 'home.step1t': 'PDF ან ფოტოები. ტექსტს ჩვენივე სერვერზე ვკითხულობთ.',
  'home.step2': 'შემოწმება', 'home.step2t': 'ორიგინალი ყოველი ხაზის გვერდით. საეჭვო ფასები მონიშნულია.',
  'home.step3': 'გამოქვეყნება', 'home.step3t': 'სწრაფი გვერდი QR კოდით, ერთ ან ორ ენაზე.',
  'lang.en': 'ინგლისური', 'lang.ka': 'ქართული', 'lang.ru': 'რუსული',
  'edit.save': 'შეინახეთ ეს ბმული: მხოლოდ მისით შეძლებთ მენიუს რედაქტირებას. ანგარიში და ელფოსტა არ გვაქვს.',
  'edit.copy': 'რედაქტირების ბმულის კოპირება', 'edit.copied': 'დაკოპირდა',
  'progress.title': 'თქვენი მენიუ იკითხება',
  'progress.queued': 'ველოდებით თავისუფალ რიგს', 'progress.starting': 'იწყება', 'progress.reading': 'ფაილი იკითხება', 'progress.ocr': 'სურათიდან ტექსტი იკითხება', 'progress.understanding': 'ხელოვნური ინტელექტი კერძებს და ფასებს ალაგებს', 'progress.checking': 'ფასები ორიგინალს ედარება', 'progress.translating': 'ითარგმნება',
  'failed.title': 'ამ მენიუს წაკითხვა ვერ მოხერხდა',
  'review.title': 'შეამოწმეთ თითოეული ხაზი',
  'review.lede': 'ორიგინალი მარცხნივაა. გაასწორეთ ყველაფერი, რაც არასწორია. წითლად მონიშნულ ხაზებს ყურადღება სჭირდება: ფასი ორიგინალში არ არის, ან ფასი საერთოდ არ აქვს.',
  'review.original': 'ორიგინალი', 'review.page': 'გვერდი',
  'review.section': 'განყოფილება', 'review.name': 'კერძი', 'review.description': 'აღწერა', 'review.price': 'ფასი (₾)',
  'review.allergens': 'ალერგენები', 'review.dietary': 'ნიშნები', 'review.remove': 'წაშლა', 'review.addItem': 'კერძის დამატება', 'review.addSection': 'განყოფილების დამატება',
  'review.save': 'ცვლილებების შენახვა', 'review.saved': 'შენახულია.', 'review.confirm': 'სწორია',
  'review.allergenNote': 'ალერგენებს და ნიშნებს ხელოვნური ინტელექტი არასოდეს ავსებს. თუ გსურთ, თავად დაამატეთ.',
  'flag.price_not_in_source': 'ფასი ორიგინალში ვერ მოიძებნა', 'flag.no_price': 'ფასი არ არის', 'flag.suspicious_text': 'ბრძანებას ან ბმულს ჰგავს და არა კერძს', 'flag.name_not_in_source': 'სახელი ორიგინალში ვერ მოიძებნა', 'flag.confirmed': 'თქვენ მიერ შემოწმებული',
  'translate.title': 'მეორე ენა', 'translate.button': 'თარგმნა ხელოვნური ინტელექტით', 'translate.note': 'მანქანური თარგმანი თქვენს გვერდზე მონიშნული იქნება, სანამ შემოწმებულად არ მონიშნავთ.', 'translate.reviewed': 'თარგმანი შევამოწმე', 'translate.none': 'თარგმნისთვის საჭიროა ხელოვნური ინტელექტის მოდელი, რომელიც ამ სერვერზე ჩართული არ არის.',
  'publish.title': 'გამოქვეყნება', 'publish.name': 'დაწესებულების სახელი', 'publish.slug': 'გვერდის მისამართი', 'publish.theme': 'იერსახე', 'publish.accent': 'აქცენტის ფერი', 'publish.adjusted': 'შეიცვალა {color}-ით, რომ ტექსტი წაკითხვადი დარჩეს.',
  'publish.confirm': 'თითოეული ხაზი შევამოწმე და ამ მენიუს ფასებსა და ალერგენებზე პასუხისმგებელი ვარ.', 'publish.button': 'მენიუს გამოქვეყნება', 'publish.open': 'კიდევ {n} ხაზია მონიშნული',
  'done.title': 'თქვენი მენიუ გამოქვეყნდა', 'done.qr': 'QR კოდის ჩამოტვირთვა', 'done.unpublish': 'გამოქვეყნების გაუქმება', 'done.delete': 'ყველაფრის წაშლა', 'done.open': 'მენიუს გვერდის გახსნა',
  'deleted': 'თქვენი მენიუ და ფაილები წაიშალა.',
  'sample.title': 'ნიმუში: რა წაიკითხა მოგონილი კაფეს მენიუდან', 'sample.note': 'მხოლოდ სანახავად. რედაქტირებისთვის ატვირთეთ თქვენი მენიუ.',
  'report.title': 'მენიუს გვერდის შესახებ შეტყობინება', 'report.reason': 'რა არის არასწორი?', 'report.details': 'დეტალები (არასავალდებულო)', 'report.send': 'გაგზავნა', 'report.sent': 'გმადლობთ. ყველა შეტყობინებას ორ სამუშაო დღეში ვიხილავთ.',
  'reason.wrong': 'არასწორი ფასები ან კერძები', 'reason.offensive': 'შეურაცხმყოფელი შინაარსი', 'reason.impersonation': 'სხვა დაწესებულებად ასაღებს თავს', 'reason.unsafe': 'ალერგენების სახიფათო ინფორმაცია', 'reason.other': 'სხვა',
  'error.generic': 'რაღაც შეცდომა მოხდა. სცადეთ თავიდან.', 'error.notfound': 'ეს ბმული არასწორია, ან მენიუ წაიშალა.',
};

@Injectable({ providedIn: 'root' })
export class I18n {
  readonly lang = signal<Lang>(typeof navigator !== 'undefined' && navigator.language?.startsWith('ka') ? 'ka' : 'en');
  private readonly table = computed(() => (this.lang() === 'ka' ? KA : EN));

  constructor() {
    document.documentElement.lang = this.lang();
  }

  t(key: Key, values?: Record<string, string | number>): string {
    let text = this.table()[key] ?? EN[key] ?? key;
    for (const [name, value] of Object.entries(values ?? {})) text = text.replace(`{${name}}`, String(value));
    return text;
  }

  toggle(): void {
    this.lang.set(this.lang() === 'en' ? 'ka' : 'en');
    document.documentElement.lang = this.lang();
  }
}

export type I18nKey = Key;
