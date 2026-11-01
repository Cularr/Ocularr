import React, { useMemo } from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import { AlternateTitle } from 'Series/Series';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import styles from './SceneInfo.module.css';

interface SceneInfoProps {
  volumeNumber?: number;
  chapterNumber?: number;
  sceneVolumeNumber?: number;
  sceneChapterNumber?: number;
  sceneAbsoluteChapterNumber?: number;
  alternateTitles: AlternateTitle[];
  ordering?: string;
}

function SceneInfo(props: SceneInfoProps) {
  const {
    volumeNumber,
    chapterNumber,
    sceneVolumeNumber,
    sceneChapterNumber,
    sceneAbsoluteChapterNumber,
    alternateTitles,
    ordering,
  } = props;

  const groupedAlternateTitles = useMemo(() => {
    const reducedAlternateTitles = alternateTitles.map((alternateTitle) => {
      let suffix = '';

      const altSceneVolumeNumber =
        sceneVolumeNumber === undefined ? volumeNumber : sceneVolumeNumber;
      const altSceneChapterNumber =
        sceneChapterNumber === undefined ? chapterNumber : sceneChapterNumber;

      const mappingVolumeNumber =
        alternateTitle.sceneOrigin === 'tvdb'
          ? volumeNumber
          : altSceneVolumeNumber;
      const altVolumeNumber =
        alternateTitle.sceneVolumeNumber !== -1 &&
        alternateTitle.sceneVolumeNumber !== undefined
          ? alternateTitle.sceneVolumeNumber
          : mappingVolumeNumber;
      const altChapterNumber =
        alternateTitle.sceneOrigin === 'tvdb'
          ? chapterNumber
          : altSceneChapterNumber;

      if (altChapterNumber !== altSceneChapterNumber) {
        suffix = `S${padNumber(altVolumeNumber as number, 2)}E${padNumber(
          altChapterNumber as number,
          2
        )}`;
      } else if (altVolumeNumber !== altSceneVolumeNumber) {
        suffix = `S${padNumber(altVolumeNumber as number, 2)}`;
      }

      return {
        alternateTitle,
        title: alternateTitle.title,
        suffix,
        comment: alternateTitle.comment,
      };
    });

    return Object.values(
      reducedAlternateTitles.reduce(
        (
          acc: Record<
            string,
            { title: string; suffix: string; comment: string }
          >,
          alternateTitle
        ) => {
          const key = alternateTitle.suffix
            ? `${alternateTitle.title} ${alternateTitle.suffix}`
            : alternateTitle.title;
          const item = acc[key];

          if (item) {
            item.comment = alternateTitle.comment
              ? `${item.comment}/${alternateTitle.comment}`
              : item.comment;
          } else {
            acc[key] = {
              title: alternateTitle.title,
              suffix: alternateTitle.suffix,
              comment: alternateTitle.comment ?? '',
            };
          }

          return acc;
        },
        {}
      )
    );
  }, [
    alternateTitles,
    volumeNumber,
    chapterNumber,
    sceneVolumeNumber,
    sceneChapterNumber,
  ]);

  return (
    <DescriptionList className={styles.descriptionList}>
      {sceneVolumeNumber === undefined ? null : (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Season')}
          data={sceneVolumeNumber}
        />
      )}

      {sceneChapterNumber === undefined ? null : (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Episode')}
          data={sceneChapterNumber}
        />
      )}

      {ordering === 'sequential' && sceneAbsoluteChapterNumber !== undefined ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={translate('Absolute')}
          data={sceneAbsoluteChapterNumber}
        />
      ) : null}

      {alternateTitles.length ? (
        <DescriptionListItem
          titleClassName={styles.title}
          descriptionClassName={styles.description}
          title={
            groupedAlternateTitles.length === 1
              ? translate('Title')
              : translate('Titles')
          }
          data={
            <div>
              {groupedAlternateTitles.map(({ title, suffix, comment }) => {
                return (
                  <div key={`${title} ${suffix}`}>
                    {title}
                    {suffix && <span> ({suffix})</span>}
                    {comment ? (
                      <span className={styles.comment}> {comment}</span>
                    ) : null}
                  </div>
                );
              })}
            </div>
          }
        />
      ) : null}
    </DescriptionList>
  );
}

export default SceneInfo;
