interface MediaInfo {
  containerFormat?: string;
  pageCount: number;
  imageFormat?: string;
  imageWidth: number;
  imageHeight: number;
  resolution?: string;
  colorProfile?: string;
  qualitySource?: string;
  title?: string;
  languageISO?: string;
  publisher?: string;
  contentRating?: string;
  storyArc?: string;
  scanInformation?: string;
  isRightToLeft: boolean;
  isWebtoon: boolean;
  readingDirection?: string;
  writers?: string;
  pencillers?: string;
  inkers?: string;
  colorists?: string;
  letterers?: string;
  coverArtists?: string;
  translators?: string;
}

export default MediaInfo;
