export const volumeTokens = [
  { token: '{volume:0}', example: '1' },
  { token: '{volume:00}', example: '01' },
];

export const volumeTitleTokens = [
  { token: '{Volume Title}', example: 'Part 1!' },
  { token: '{Volume CleanTitle}', example: 'Part 1' },
];

export const workTokens = [
  { token: '{chapter:0}', example: '1' },
  { token: '{chapter:00}', example: '01' },
];

export const releaseDateTokens = [
  { token: '{Release-Date}', example: '2013-10-30' },
  { token: '{Release Date}', example: '2013 10 30' },
];

export const absoluteTokens = [
  { token: '{absolute:0}', example: '1' },
  { token: '{absolute:00}', example: '01' },
  { token: '{absolute:000}', example: '001' },
];

export const chapterTitleTokens = [
  { token: '{Chapter Title}', example: "Chapter's Title", footNotes: '1' },
  { token: '{Chapter CleanTitle}', example: 'Chapters Title', footNotes: '1' },
  { token: '{Chapter PageCount}', example: '24' },
  { token: '{Chapter Year}', example: '2013' },
];

export const qualityTokens = [
  { token: '{Quality Full}', example: 'Digital HQ Proper' },
  { token: '{Quality Title}', example: 'Digital HQ' },
  { token: '{Quality Proper}', example: 'Proper' },
  { token: '{Quality Real}', example: 'REAL' },
];

export const otherTokens = [
  { token: '{Release Group}', example: 'Rls Grp', footNotes: '1' },
  { token: '{Release Hash}', example: 'ABCDEFGH' },
  { token: '{Release Type}', example: 'SingleChapter' },
  { token: '{Custom Formats}', example: 'Colored English' },
  {
    token: '{Custom Format:FormatName}',
    example: 'Colored',
    footNotes: '2',
  },
];

export const originalTokens = [
  {
    token: '{Original Title}',
    example: "The.Series.Title's!.C01.FHD.Digital-GROUP",
  },
  {
    token: '{Original Filename}',
    example: "The.Series.Title's!.C01.FHD.Digital",
  },
];

export const editionTokens = [
  { token: '{Edition Name}', example: 'Deluxe Edition' },
  { token: '{Edition Language}', example: 'German' },
  {
    token: '{Edition Full}',
    example: 'Deluxe Edition - Hardcover - German',
  },
];

export const fileNameTokens = [
  {
    token:
      '{Series TitleYear} - Vol{volume:00} Ch{chapter:00} - {Chapter CleanTitle} {Quality Full}',
    example:
      "The Series Title's! (2010) - Vol01 Ch01 - Chapter Title Digital HQ Proper",
  },
  {
    token:
      '{Series TitleYear} - Vol{volume:00}Ch{chapter:00} - {Chapter CleanTitle} {Quality Full}',
    example:
      "The Series Title's! (2010) - Vol01Ch01 - Chapter Title Digital HQ Proper",
  },
  {
    token:
      '{Series.CleanTitleYear}.Vol{volume:00}.Ch{chapter:00}.{Chapter.CleanTitle}.{Quality.Full}',
    example:
      "The.Series.Title's!.2010.Vol01.Ch01.Chapter.Title.Digital.HQ.Proper",
  },
];

export const fileNameChronologicalTokens = [
  {
    token:
      '{Series Title} - {Release-Date} - {Linked Series Title }Vol{volume:00} Ch{chapter:00} {Quality Full}',
    example:
      'Weekly Shōnen Jump - 2016-03-14 - One Piece Vol2016 Ch823 Digital HQ Proper',
  },
  {
    token:
      '{Series TitleYear} - {Release-Date} - {Chapter CleanTitle} {Quality Full}',
    example:
      "The Series Title's! (2010) - 2013-10-30 - Chapter Title Digital HQ Proper",
  },
  {
    token:
      '{Series.CleanTitleYear}.{Release.Date}.{Chapter.CleanTitle}.{Quality.Full}',
    example:
      "The.Series.Title's!.2010.2013.10.30.Chapter.Title.Digital.HQ.Proper",
  },
];

export const fileNameSequentialTokens = [
  {
    token:
      '{Series TitleYear} - Vol{volume:00} Ch{chapter:00} - {absolute:000} - {Chapter CleanTitle} {Quality Full}',
    example:
      "The Series Title's! (2010) - Vol01 Ch01 - 001 - Chapter Title Digital HQ v2",
  },
  {
    token:
      '{Series TitleYear} - {absolute:000} - {Chapter CleanTitle} {Quality Full}',
    example: "The Series Title's! (2010) - 001 - Chapter Title Digital HQ v2",
  },
  {
    token:
      '{Series.CleanTitleYear}.Vol{volume:00}.Ch{chapter:00}.{absolute:000}.{Chapter.CleanTitle}.{Quality.Full}',
    example:
      "The.Series.Title's!.2010.Vol01.Ch01.001.Chapter.Title.Digital.HQ.v2",
  },
];

export const seriesTokens = [
  { token: '{Series Title}', example: "The Series Title's!", footNotes: '1' },
  {
    token: '{Series CleanTitle}',
    example: "The Series Title's!",
    footNotes: '1',
  },
  {
    token: '{Series TitleYear}',
    example: "The Series Title's! (2010)",
    footNotes: '1',
  },
  {
    token: '{Series CleanTitleYear}',
    example: "The Series Title's! 2010",
    footNotes: '1',
  },
  {
    token: '{Series TitleWithoutYear}',
    example: "The Series Title's!",
    footNotes: '1',
  },
  {
    token: '{Series CleanTitleWithoutYear}',
    example: "The Series Title's!",
    footNotes: '1',
  },
  {
    token: '{Series TitleThe}',
    example: "Series Title's!, The",
    footNotes: '1',
  },
  {
    token: '{Series CleanTitleThe}',
    example: "Series Title's!, The",
    footNotes: '1',
  },
  {
    token: '{Series TitleTheYear}',
    example: "Series Title's!, The (2010)",
    footNotes: '1',
  },
  {
    token: '{Series CleanTitleTheYear}',
    example: "Series Title's!, The 2010",
    footNotes: '1',
  },
  {
    token: '{Series TitleTheWithoutYear}',
    example: "Series Title's!, The",
    footNotes: '1',
  },
  {
    token: '{Series CleanTitleTheWithoutYear}',
    example: "Series Title's!, The",
    footNotes: '1',
  },
  { token: '{Series TitleFirstCharacter}', example: 'S', footNotes: '1' },
  { token: '{Series Year}', example: '2010' },
];

export const linkedSeriesTokens = [
  { token: '{Linked Series Title}', example: 'One Piece', footNotes: '1' },
];

export const seriesIdTokens = [
  {
    token: '{Series GutterId}',
    example: '00000000-0000-0000-0000-000000012345',
  },
  { token: '{MangaBakaId}', example: '12345', footNotes: '1' },
  { token: '{AniListId}', example: '30013', footNotes: '1' },
  { token: '{MyAnimeListId}', example: '13', footNotes: '1' },
  { token: '{MangaUpdatesId}', example: 'pb8uwds', footNotes: '1' },
  { token: '{KitsuId}', example: '38', footNotes: '1' },
  { token: '{ComicVineId}', example: '4050-12345', footNotes: '1' },
  { token: '{MetronId}', example: '123', footNotes: '1' },
];
