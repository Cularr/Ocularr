import React, { useCallback, useState } from 'react';
import SelectInput, { SelectInputOption } from 'Components/Form/SelectInput';
import TextInput from 'Components/Form/TextInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import ModalSection from 'Components/ModalSection';
import { icons, sizes } from 'Helpers/Props';
import { Size } from 'Helpers/Props/sizes';
import translate from 'Utilities/String/translate';
import {
  comicInfoTokens,
  creatorTokens,
  seriesInfoTokens,
} from './comicNamingTokens';
import NamingOption from './NamingOption';
import TokenCase from './TokenCase';
import TokenSeparator from './TokenSeparator';
import { NamingSettingsModel } from './useNamingSettings';
import styles from './NamingModal.module.css';

interface Token {
  token: string;
  example: string;
  footNotes?: string;
  notes?: string[];
}

interface TokenGroup {
  legend: string;
  caption?: string;
  tokens: Token[];
  size?: Extract<Size, 'large'>;
  isFullFilename?: boolean;
}

function withFootNotes(
  tokens: Token[],
  notes: Record<string, string>
): Token[] {
  return tokens.map((token) =>
    token.footNotes
      ? {
          ...token,
          notes: token.footNotes
            .split(',')
            .map((id) => notes[id.trim()])
            .filter((note): note is string => note != null),
        }
      : token
  );
}

interface TokenFlags {
  volume: boolean;
  volumeTitle: boolean;
  work: boolean;
  chronological: boolean;
  sequential: boolean;
  additional: boolean;
}

type SeparatorInputOption = Omit<SelectInputOption, 'key'> & {
  key: TokenSeparator;
};

type CaseInputOption = Omit<SelectInputOption, 'key'> & {
  key: TokenCase;
};

const separatorOptions: SeparatorInputOption[] = [
  {
    key: ' ',
    get value() {
      return `${translate('Space')} ( )`;
    },
  },
  {
    key: '.',
    get value() {
      return `${translate('Period')} (.)`;
    },
  },
  {
    key: '_',
    get value() {
      return `${translate('Underscore')} (_)`;
    },
  },
  {
    key: '-',
    get value() {
      return `${translate('Dash')} (-)`;
    },
  },
];

const caseOptions: CaseInputOption[] = [
  {
    key: 'title',
    get value() {
      return translate('DefaultCase');
    },
  },
  {
    key: 'lower',
    get value() {
      return translate('Lowercase');
    },
  },
  {
    key: 'upper',
    get value() {
      return translate('Uppercase');
    },
  },
];

const fileNameTokens = [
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

const fileNameChronologicalTokens = [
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

const fileNameSequentialTokens = [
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

const seriesTokens = [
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

const linkedSeriesTokens = [
  { token: '{Linked Series Title}', example: 'One Piece', footNotes: '1' },
];

const seriesIdTokens = [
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

const volumeTokens = [
  { token: '{volume:0}', example: '1' },
  { token: '{volume:00}', example: '01' },
];

const volumeTitleTokens = [
  { token: '{Volume Title}', example: 'Part 1!' },
  { token: '{Volume CleanTitle}', example: 'Part 1' },
];

const workTokens = [
  { token: '{chapter:0}', example: '1' },
  { token: '{chapter:00}', example: '01' },
];

const releaseDateTokens = [
  { token: '{Release-Date}', example: '2013-10-30' },
  { token: '{Release Date}', example: '2013 10 30' },
];

const absoluteTokens = [
  { token: '{absolute:0}', example: '1' },
  { token: '{absolute:00}', example: '01' },
  { token: '{absolute:000}', example: '001' },
];

const chapterTitleTokens = [
  { token: '{Chapter Title}', example: "Chapter's Title", footNotes: '1' },
  { token: '{Chapter CleanTitle}', example: 'Chapters Title', footNotes: '1' },
  { token: '{Chapter PageCount}', example: '24' },
  { token: '{Chapter Year}', example: '2013' },
];

const qualityTokens = [
  { token: '{Quality Full}', example: 'Digital HQ Proper' },
  { token: '{Quality Title}', example: 'Digital HQ' },
  { token: '{Quality Proper}', example: 'Proper' },
  { token: '{Quality Real}', example: 'REAL' },
];

const otherTokens = [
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

const originalTokens = [
  {
    token: '{Original Title}',
    example: "The.Series.Title's!.C01.FHD.Digital-GROUP",
  },
  {
    token: '{Original Filename}',
    example: "The.Series.Title's!.C01.FHD.Digital",
  },
];

function getNamingTokenGroups({
  volume,
  volumeTitle,
  work,
  chronological,
  sequential,
  additional,
}: TokenFlags): TokenGroup[] {
  const groups: TokenGroup[] = [];

  if (work) {
    const presets: Token[] = [];

    if (chronological) {
      presets.push(...fileNameChronologicalTokens);
    }

    if (sequential) {
      presets.push(...fileNameSequentialTokens);
    }

    presets.push(...fileNameTokens);

    groups.push({
      legend: translate('Presets'),
      caption: translate('NamingPresetsHelpText'),
      tokens: presets,
      size: sizes.LARGE,
      isFullFilename: true,
    });
  }

  groups.push({
    legend: translate('SeriesSingular'),
    tokens: withFootNotes(
      work ? [...seriesTokens, ...linkedSeriesTokens] : seriesTokens,
      { 1: translate('SeriesFootNote') }
    ),
  });

  groups.push({
    legend: translate('SeriesID'),
    tokens: withFootNotes(seriesIdTokens, {
      1: translate('SeriesIdFootNote'),
    }),
  });

  groups.push({ legend: translate('SeriesInfo'), tokens: seriesInfoTokens });
  groups.push({ legend: translate('Creators'), tokens: creatorTokens });

  if (volume || volumeTitle) {
    groups.push({
      legend: translate('Volume'),
      tokens: [
        ...(volume ? volumeTokens : []),
        ...(volumeTitle ? volumeTitleTokens : []),
      ],
    });
  }

  if (work) {
    groups.push({ legend: translate('Chapter'), tokens: workTokens });
    groups.push({
      legend: translate('ReleaseDate'),
      tokens: releaseDateTokens,
    });

    if (sequential) {
      groups.push({
        legend: translate('AbsoluteChapterNumber'),
        tokens: absoluteTokens,
      });
    }
  }

  if (additional) {
    groups.push({
      legend: translate('ChapterTitle'),
      tokens: withFootNotes(chapterTitleTokens, {
        1: translate('ChapterTitleFootNote'),
      }),
    });

    groups.push({ legend: translate('Quality'), tokens: qualityTokens });

    groups.push({ legend: translate('MediaInfo'), tokens: comicInfoTokens });

    groups.push({
      legend: translate('Other'),
      tokens: withFootNotes(otherTokens, {
        1: translate('ReleaseGroupFootNote'),
        2: translate('CustomFormatFootNote'),
      }),
    });

    groups.push({
      legend: translate('Original'),
      tokens: originalTokens,
      size: sizes.LARGE,
    });
  }

  return groups;
}

export interface NamingModalOptions {
  name: keyof Pick<
    NamingSettingsModel,
    | 'hierarchicalChapterFormat'
    | 'chronologicalChapterFormat'
    | 'sequentialChapterFormat'
    | 'seriesFolderFormat'
    | 'volumeFolderFormat'
    | 'specialsFolderFormat'
  >;
  volume?: boolean;
  volumeTitle?: boolean;
  work?: boolean;
  chronological?: boolean;
  sequential?: boolean;
  additional?: boolean;
}

interface NamingModalProps extends NamingModalOptions {
  isOpen: boolean;
  value: string;
  onInputChange: ({ name, value }: { name: string; value: string }) => void;
  onModalClose: () => void;
}

function NamingModal(props: NamingModalProps) {
  const {
    isOpen,
    name,
    value,
    volume = false,
    volumeTitle = false,
    work = false,
    chronological = false,
    sequential = false,
    additional = false,
    onInputChange,
    onModalClose,
  } = props;

  const [tokenSeparator, setTokenSeparator] = useState<TokenSeparator>(' ');
  const [tokenCase, setTokenCase] = useState<TokenCase>('title');
  const [selectionStart, setSelectionStart] = useState<number | null>(null);
  const [selectionEnd, setSelectionEnd] = useState<number | null>(null);

  const handleTokenSeparatorChange = useCallback(
    ({ value }: { value: string }) => {
      setTokenSeparator(value as TokenSeparator);
    },
    [setTokenSeparator]
  );

  const handleTokenCaseChange = useCallback(
    ({ value }: { value: string }) => {
      setTokenCase(value as TokenCase);
    },
    [setTokenCase]
  );

  const handleInputSelectionChange = useCallback(
    (selectionStart: number | null, selectionEnd: number | null) => {
      setSelectionStart(selectionStart);
      setSelectionEnd(selectionEnd);
    },
    [setSelectionStart, setSelectionEnd]
  );

  const handleOptionPress = useCallback(
    ({
      isFullFilename,
      tokenValue,
    }: {
      isFullFilename: boolean;
      tokenValue: string;
    }) => {
      if (isFullFilename) {
        onInputChange({ name, value: tokenValue });
      } else if (selectionStart == null || selectionEnd == null) {
        onInputChange({
          name,
          value: `${value}${tokenValue}`,
        });
      } else {
        const start = value.substring(0, selectionStart);
        const end = value.substring(selectionEnd);
        const newValue = `${start}${tokenValue}${end}`;
        const caret = selectionStart + tokenValue.length;

        onInputChange({ name, value: newValue });

        setSelectionStart(caret);
        setSelectionEnd(caret);
      }
    },
    [name, value, selectionEnd, selectionStart, onInputChange]
  );

  const tokenGroups = getNamingTokenGroups({
    volume,
    volumeTitle,
    work,
    chronological,
    sequential,
    additional,
  });

  return (
    <Modal isOpen={isOpen} onModalClose={onModalClose}>
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {work ? translate('FileNameTokens') : translate('FolderNameTokens')}
        </ModalHeader>

        <ModalBody>
          <div className={styles.builder}>
            <TextInput
              className={styles.formatInput}
              name={name}
              value={value}
              onChange={onInputChange}
              onSelectionChange={handleInputSelectionChange}
            />

            <div className={styles.controls}>
              <div className={styles.control}>
                <span className={styles.controlLabel}>
                  {translate('Separator')}
                </span>

                <SelectInput
                  className={styles.namingSelect}
                  name="separator"
                  value={tokenSeparator}
                  values={separatorOptions}
                  onChange={handleTokenSeparatorChange}
                />
              </div>

              <div className={styles.control}>
                <span className={styles.controlLabel}>
                  {translate('Capitalization')}
                </span>

                <SelectInput
                  className={styles.namingSelect}
                  name="case"
                  value={tokenCase}
                  values={caseOptions}
                  onChange={handleTokenCaseChange}
                />
              </div>
            </div>
          </div>

          <div className={styles.instruction}>
            <Icon name={icons.INFO} />
            <span>{translate('NamingTokenSelectHelpText')}</span>
          </div>

          {tokenGroups.map((group) => (
            <ModalSection key={group.legend} title={group.legend}>
              {group.caption ? (
                <p className={styles.caption}>{group.caption}</p>
              ) : null}

              <div className={styles.groups}>
                {group.tokens.map(({ token, example, notes }) => (
                  <NamingOption
                    key={token}
                    token={token}
                    example={example}
                    notes={notes}
                    isFullFilename={group.isFullFilename}
                    size={group.size}
                    tokenSeparator={tokenSeparator}
                    tokenCase={tokenCase}
                    onPress={handleOptionPress}
                  />
                ))}
              </div>
            </ModalSection>
          ))}
        </ModalBody>

        <ModalFooter>
          <Button onPress={onModalClose}>{translate('Close')}</Button>
        </ModalFooter>
      </ModalContent>
    </Modal>
  );
}

export default NamingModal;
