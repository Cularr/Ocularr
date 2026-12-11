import React from 'react';
import FieldSet from 'Components/FieldSet';
import SeriesTitleLink from 'Series/SeriesTitleLink';
import translate from 'Utilities/String/translate';
import ChapterFormats from 'Work/ChapterFormats';
import formatWorkNumber from 'Work/formatWorkNumber';
import { ParseModel } from './ParseModel';
import ParseResultEdition from './ParseResultEdition';
import ParseResultItem from './ParseResultItem';
import styles from './ParseResult.module.css';

interface ParseResultProps {
  item: ParseModel;
}

function ParseResult(props: ParseResultProps) {
  const { item } = props;
  const {
    customFormats,
    customFormatScore,
    works,
    languages,
    parsedWorkInfo,
    series,
  } = item;

  const {
    releaseTitle,
    seriesTitle,
    seriesTitleInfo,
    releaseGroup,
    publisher,
    releaseHash,
    volumeNumbers = [],
    chapterNumbers,
    absoluteChapterNumbers,
    packChapterNumbers,
    issueLabel,
    isChapterPart,
    chapterPart,
    chapterPartTotal,
    special,
    fullVolume,
    isMultiVolume,
    isPartialVolume,
    isVolumeExtra,
    isChronological,
    releaseDate,
    quality,
  } = parsedWorkInfo;

  const finalLanguages = languages ?? parsedWorkInfo.languages;

  return (
    <div>
      <FieldSet legend={translate('Release')}>
        <ParseResultItem
          title={translate('ReleaseTitle')}
          data={releaseTitle}
        />

        <ParseResultItem title={translate('SeriesTitle')} data={seriesTitle} />

        <ParseResultItem
          title={translate('Year')}
          data={seriesTitleInfo.year > 0 ? seriesTitleInfo.year : '-'}
        />

        <ParseResultItem
          title={translate('AllTitles')}
          data={
            seriesTitleInfo.allTitles?.length > 0
              ? seriesTitleInfo.allTitles.join(', ')
              : '-'
          }
        />

        <ParseResultItem
          title={translate('Publisher')}
          data={publisher ?? '-'}
        />

        <ParseResultItem
          title={translate('ReleaseGroup')}
          data={releaseGroup ?? '-'}
        />

        <ParseResultItem
          title={translate('ReleaseHash')}
          data={releaseHash ? releaseHash : '-'}
        />
      </FieldSet>

      <FieldSet legend={translate('VolumesAndChapters')}>
        <div className={styles.container}>
          <div className={styles.column}>
            <ParseResultItem
              title={
                volumeNumbers.length > 1
                  ? translate('VolumeNumbers')
                  : translate('VolumeNumber')
              }
              data={
                volumeNumbers.length === 0 ||
                (volumeNumbers.length === 1 &&
                  volumeNumbers[0] === 0 &&
                  (absoluteChapterNumbers.length || isChronological))
                  ? '-'
                  : volumeNumbers.join(', ')
              }
            />

            <ParseResultItem
              title={translate('ChapterNumbers')}
              data={chapterNumbers.join(', ') || '-'}
            />

            <ParseResultItem
              title={translate('AbsoluteChapterNumbers')}
              data={
                absoluteChapterNumbers.length
                  ? absoluteChapterNumbers.join(', ')
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('Issue')}
              data={issueLabel ?? '-'}
            />

            <ParseResultItem
              title={translate('ChapterPart')}
              data={
                isChapterPart && chapterPart
                  ? `${chapterPart}/${chapterPartTotal ?? '?'}`
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('PackChapters')}
              data={
                packChapterNumbers.length
                  ? `${packChapterNumbers[0]}-${
                      packChapterNumbers[packChapterNumbers.length - 1]
                    }`
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('ReleaseDate')}
              data={releaseDate ?? '-'}
            />
          </div>

          <div className={styles.column}>
            <ParseResultItem
              title={translate('Chronological')}
              data={isChronological ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('Special')}
              data={special ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('FullVolume')}
              data={fullVolume ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('MultiVolume')}
              data={isMultiVolume ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('PartialVolume')}
              data={isPartialVolume ? translate('True') : translate('False')}
            />

            <ParseResultItem
              title={translate('VolumeExtra')}
              data={isVolumeExtra ? translate('True') : translate('False')}
            />
          </div>
        </div>
      </FieldSet>

      <ParseResultEdition parsedWorkInfo={parsedWorkInfo} />

      <FieldSet legend={translate('Quality')}>
        <div className={styles.container}>
          <div className={styles.column}>
            <ParseResultItem
              title={translate('Quality')}
              data={quality.quality.name}
            />
            <ParseResultItem
              title={translate('Proper')}
              data={
                quality.revision.version > 1 && !quality.revision.isRepack
                  ? translate('True')
                  : '-'
              }
            />

            <ParseResultItem
              title={translate('Repack')}
              data={quality.revision.isRepack ? translate('True') : '-'}
            />
          </div>

          <div className={styles.column}>
            <ParseResultItem
              title={translate('Version')}
              data={
                quality.revision.version > 1 ? quality.revision.version : '-'
              }
            />

            <ParseResultItem
              title={translate('Real')}
              data={quality.revision.real ? translate('True') : '-'}
            />
          </div>
        </div>
      </FieldSet>

      <FieldSet legend={translate('Languages')}>
        <ParseResultItem
          title={translate('Languages')}
          data={finalLanguages.map((l) => l.name).join(', ')}
        />
      </FieldSet>

      <FieldSet legend={translate('Details')}>
        <ParseResultItem
          title={translate('MatchedToSeries')}
          data={
            series ? (
              <SeriesTitleLink
                seriesId={series.id}
                titleSlug={series.titleSlug}
                title={series.title}
              />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('MatchedToVolume')}
          data={
            works.length
              ? [...new Set(works.map((e) => e.volumeNumber))].join(', ')
              : '-'
          }
        />

        <ParseResultItem
          title={translate('MatchedToChapters')}
          data={
            works.length ? (
              <div>
                {works.map((e) => {
                  return (
                    <div key={e.id}>
                      {formatWorkNumber(e, true, series?.chapterTerm)}
                      {series?.ordering === 'sequential' && e.absoluteNumber
                        ? ` (${e.absoluteNumber})`
                        : ''}{' '}
                      {` - ${e.title}`}
                    </div>
                  );
                })}
              </div>
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('CustomFormats')}
          data={
            customFormats?.length ? (
              <ChapterFormats formats={customFormats} />
            ) : (
              '-'
            )
          }
        />

        <ParseResultItem
          title={translate('CustomFormatScore')}
          data={customFormatScore}
        />
      </FieldSet>
    </div>
  );
}

export default ParseResult;
