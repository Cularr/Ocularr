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
import { NamingFormat } from './getNamingFormatTexts';
import {
  absoluteTokens,
  chapterTitleTokens,
  editionTokens,
  fileNameChronologicalTokens,
  fileNameSequentialTokens,
  fileNameTokens,
  linkedSeriesTokens,
  originalTokens,
  otherTokens,
  qualityTokens,
  releaseDateTokens,
  seriesIdTokens,
  seriesTokens,
  volumeTitleTokens,
  volumeTokens,
  workTokens,
} from './NamingModalTokens';
import NamingOption from './NamingOption';
import TokenCase from './TokenCase';
import TokenSeparator from './TokenSeparator';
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
  edition: boolean;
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

function getNamingTokenGroups({
  edition,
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

  if (volume || edition) {
    groups.push({ legend: translate('Edition'), tokens: editionTokens });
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
  name: NamingFormat;
  edition?: boolean;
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
    edition = false,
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
    edition,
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
