import React, { useCallback, useEffect, useMemo, useState } from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import Button from 'Components/Link/Button';
import SpinnerErrorButton from 'Components/Link/SpinnerErrorButton';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import DownloadProtocol from 'DownloadClient/DownloadProtocol';
import usePrevious from 'Helpers/Hooks/usePrevious';
import SelectEditionModal from 'InteractiveImport/Edition/SelectEditionModal';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectQualityModal from 'InteractiveImport/Quality/SelectQualityModal';
import SelectSeriesModal from 'InteractiveImport/Series/SelectSeriesModal';
import {
  getChapterVolumeIds,
  getVolumeLabel,
  getVolumeWorks,
  getWorksEditionId,
  VolumeSelection,
} from 'InteractiveImport/Volume/getVolumeSelection';
import SelectVolumeModal from 'InteractiveImport/Volume/SelectVolumeModal';
import SelectWorkModal from 'InteractiveImport/Work/SelectWorkModal';
import { SelectedWork } from 'InteractiveImport/Work/SelectWorkModalContent';
import { ReleaseWork, useGrabRelease } from 'InteractiveSearch/useReleases';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import Series from 'Series/Series';
import { useSingleSeries } from 'Series/useSeries';
import { useEnabledDownloadClients } from 'Settings/DownloadClients/DownloadClients/useDownloadClients';
import translate from 'Utilities/String/translate';
import formatVolumeNumbers from 'Volume/formatVolumeNumbers';
import formatWorkNumber from 'Work/formatWorkNumber';
import { getCoveredWorks } from 'Work/getChildWorks';
import { getEditionChoices } from 'Work/getEditionSource';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import WorkLanguages from 'Work/WorkLanguages';
import WorkQuality from 'Work/WorkQuality';
import { getWorkTerm } from 'Work/workTerms';
import SelectDownloadClientModal from './DownloadClient/SelectDownloadClientModal';
import OverrideMatchData from './OverrideMatchData';
import styles from './OverrideMatchModalContent.module.css';

type SelectType =
  | 'select'
  | 'series'
  | 'volume'
  | 'edition'
  | 'work'
  | 'quality'
  | 'language'
  | 'downloadClient';

function toReleaseWork(work: Work): ReleaseWork {
  return {
    id: work.id,
    kind: work.kind,
    volumeNumber: work.volumeNumber,
    chapterNumber: work.number,
    numberLabel: work.numberLabel,
    absoluteChapterNumber: work.absoluteNumber,
    title: work.title,
  };
}

export interface OverrideMatchModalContentProps {
  indexerId: number;
  title: string;
  guid: string;
  seriesId?: number;
  works: ReleaseWork[];
  languages: Language[];
  quality: QualityModel;
  protocol: DownloadProtocol;
  isGrabbing: boolean;
  grabError?: string;
  grabRelease: ReturnType<typeof useGrabRelease>['grabRelease'];
  onModalClose(): void;
}

function OverrideMatchModalContent(props: OverrideMatchModalContentProps) {
  const modalTitle = translate('ManualGrab');
  const {
    indexerId,
    title,
    guid,
    protocol,
    isGrabbing,
    grabError,
    grabRelease,
    onModalClose,
  } = props;

  const [seriesId, setSeriesId] = useState(props.seriesId);
  const [volumeNumbers, setVolumeNumbers] = useState(() =>
    [
      ...new Set(
        props.works
          .map((e) => e.volumeNumber)
          .filter((n): n is number => n != null)
      ),
    ].sort((a, b) => a - b)
  );
  const [keptEditionId, setKeptEditionId] = useState<number>();
  const [works, setWorks] = useState(props.works);
  const [languages, setLanguages] = useState(props.languages);
  const [quality, setQuality] = useState(props.quality);
  const [downloadClientId, setDownloadClientId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [selectModalOpen, setSelectModalOpen] = useState<SelectType | null>(
    null
  );
  const previousIsGrabbing = usePrevious(isGrabbing);

  const series: Series | undefined = useSingleSeries(seriesId);
  const { data: downloadClients } = useEnabledDownloadClients(protocol);

  const { data: allWorks } = useWorks({ seriesId }, { isShared: false });

  const selectedWorks = useMemo(
    () => allWorks.filter(({ id }) => works.some((work) => work.id === id)),
    [allWorks, works]
  );
  const volumeWorks = useMemo(
    () => getVolumeWorks(selectedWorks),
    [selectedWorks]
  );
  const chapterWorks = useMemo(
    () => works.filter(({ kind }) => kind !== 'volume'),
    [works]
  );
  const editionId =
    (series ? getWorksEditionId(series, selectedWorks) : undefined) ??
    keptEditionId;
  const choices = useMemo(
    () =>
      series && volumeWorks.length
        ? getEditionChoices(
            series,
            allWorks,
            volumeWorks.map(({ id }) => id)
          )
        : [],
    [series, allWorks, volumeWorks]
  );
  const edition = choices.find((choice) => choice.edition.id === editionId);
  const selectedVolumeIds = useMemo(
    () =>
      volumeWorks.length
        ? volumeWorks.map(({ id }) => id)
        : getChapterVolumeIds(
            series,
            allWorks,
            chapterWorks.map(({ id }) => id),
            editionId
          ),
    [series, allWorks, volumeWorks, chapterWorks, editionId]
  );
  const numberLabel =
    volumeNumbers.length > 1
      ? formatVolumeNumbers(volumeNumbers)
      : volumeNumbers[0];

  const chapterInfo = useMemo(() => {
    return chapterWorks.map((work) => {
      return (
        <div key={work.id}>
          {formatWorkNumber(
            {
              kind: work.kind,
              volumeNumber: work.volumeNumber,
              number: work.chapterNumber,
              numberLabel: work.numberLabel,
            },
            volumeNumbers.length !== 1,
            series?.chapterTerm,
            series?.title
          )}
          {work.title ? ` - ${work.title}` : ''}
        </div>
      );
    });
  }, [volumeNumbers, chapterWorks, series?.chapterTerm, series?.title]);

  const onSelectModalClose = useCallback(() => {
    setSelectModalOpen(null);
  }, [setSelectModalOpen]);

  const onSelectSeriesPress = useCallback(() => {
    setSelectModalOpen('series');
  }, [setSelectModalOpen]);

  const onSeriesSelect = useCallback(
    (s: Series) => {
      setSeriesId(s.id);
      setVolumeNumbers([]);
      setKeptEditionId(undefined);
      setWorks([]);
      setSelectModalOpen(null);
    },
    [setSeriesId, setVolumeNumbers, setWorks, setSelectModalOpen]
  );

  const onSelectVolumePress = useCallback(() => {
    setSelectModalOpen('volume');
  }, [setSelectModalOpen]);

  const onVolumesSelect = useCallback(
    (selection: VolumeSelection) => {
      setVolumeNumbers(selection.volumeNumbers);
      setKeptEditionId(selection.editionId);
      setWorks(selection.works.map(toReleaseWork));
      setSelectModalOpen(null);
    },
    [setVolumeNumbers, setWorks, setSelectModalOpen]
  );

  const onSelectEditionPress = useCallback(() => {
    setSelectModalOpen('edition');
  }, [setSelectModalOpen]);

  const onEditionSelect = useCallback(
    (newEditionId: number) => {
      const choice = choices.find(({ edition }) => edition.id === newEditionId);
      const target = allWorks.filter(({ id }) =>
        choice?.volumes.some((volume) => volume.id === id)
      );
      const covered = getCoveredWorks(
        allWorks,
        target.map(({ id }) => id)
      ).map(({ id }) => id);
      const chapters = selectedWorks.filter(
        ({ id, kind }) => kind !== 'volume' && !covered.includes(id)
      );

      setKeptEditionId(newEditionId);
      setWorks([...target, ...chapters].map(toReleaseWork));
      setSelectModalOpen(null);
    },
    [choices, allWorks, selectedWorks, setWorks, setSelectModalOpen]
  );

  const onSelectWorkPress = useCallback(() => {
    setSelectModalOpen('work');
  }, [setSelectModalOpen]);

  const onWorksSelect = useCallback(
    (workMap: SelectedWork[]) => {
      setKeptEditionId(editionId);
      setWorks(workMap[0].works.map(toReleaseWork));
      setSelectModalOpen(null);
    },
    [editionId, setWorks, setSelectModalOpen]
  );

  const onSelectQualityPress = useCallback(() => {
    setSelectModalOpen('quality');
  }, [setSelectModalOpen]);

  const onQualitySelect = useCallback(
    (quality: QualityModel) => {
      setQuality(quality);
      setSelectModalOpen(null);
    },
    [setQuality, setSelectModalOpen]
  );

  const onSelectLanguagesPress = useCallback(() => {
    setSelectModalOpen('language');
  }, [setSelectModalOpen]);

  const onLanguagesSelect = useCallback(
    (languages: Language[]) => {
      setLanguages(languages);
      setSelectModalOpen(null);
    },
    [setLanguages, setSelectModalOpen]
  );

  const onSelectDownloadClientPress = useCallback(() => {
    setSelectModalOpen('downloadClient');
  }, [setSelectModalOpen]);

  const onDownloadClientSelect = useCallback(
    (downloadClientId: number) => {
      setDownloadClientId(downloadClientId);
      setSelectModalOpen(null);
    },
    [setDownloadClientId, setSelectModalOpen]
  );

  const onGrabPress = useCallback(() => {
    if (!seriesId) {
      setError(translate('OverrideGrabNoSeries'));
      return;
    } else if (!works.length) {
      setError(
        translate('OverrideGrabNoWork', {
          kind: getWorkTerm('chapter', series?.chapterTerm).pluralLowercase(),
        })
      );
      return;
    } else if (!quality) {
      setError(translate('OverrideGrabNoQuality'));
      return;
    } else if (!languages.length) {
      setError(translate('OverrideGrabNoLanguage'));
      return;
    }

    grabRelease({
      indexerId,
      guid,
      override: {
        seriesId,
        workIds: works.map((e) => e.id),
        quality,
        languages,
        downloadClientId,
      },
    });
  }, [
    indexerId,
    guid,
    series,
    seriesId,
    works,
    quality,
    languages,
    downloadClientId,
    setError,
    grabRelease,
  ]);

  useEffect(() => {
    if (!isGrabbing && previousIsGrabbing) {
      onModalClose();
    }
  }, [isGrabbing, previousIsGrabbing, onModalClose]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('OverrideGrabModalTitle', { title })}
      </ModalHeader>

      <ModalBody>
        <DescriptionList>
          <DescriptionListItem
            className={styles.item}
            title={translate('SeriesSingular')}
            data={
              <OverrideMatchData
                value={series?.title}
                onPress={onSelectSeriesPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('VolumeNumber')}
            data={
              <OverrideMatchData
                value={
                  volumeWorks.length
                    ? volumeWorks
                        .map((work) => getVolumeLabel(series, work))
                        .join(', ')
                    : numberLabel
                }
                isDisabled={!series}
                onPress={onSelectVolumePress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Edition')}
            data={
              <OverrideMatchData
                value={
                  edition
                    ? getEditionName(edition.edition, series?.chapterTerm)
                    : undefined
                }
                isDisabled={choices.length < 2}
                isOptional={true}
                onPress={onSelectEditionPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={getWorkTerm('chapter', series?.chapterTerm).plural()}
            data={
              <OverrideMatchData
                value={chapterInfo}
                isDisabled={!series}
                isOptional={volumeWorks.length > 0}
                onPress={onSelectWorkPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Quality')}
            data={
              <OverrideMatchData
                value={
                  <WorkQuality className={styles.label} quality={quality} />
                }
                onPress={onSelectQualityPress}
              />
            }
          />

          <DescriptionListItem
            className={styles.item}
            title={translate('Languages')}
            data={
              <OverrideMatchData
                value={
                  <WorkLanguages
                    className={styles.label}
                    languages={languages}
                  />
                }
                onPress={onSelectLanguagesPress}
              />
            }
          />

          {downloadClients.length > 1 ? (
            <DescriptionListItem
              className={styles.item}
              title={translate('DownloadClient')}
              data={
                <OverrideMatchData
                  value={
                    downloadClients.find(
                      (downloadClient) => downloadClient.id === downloadClientId
                    )?.name ?? translate('Default')
                  }
                  onPress={onSelectDownloadClientPress}
                />
              }
            />
          ) : null}
        </DescriptionList>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.error}>{error || grabError}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <SpinnerErrorButton
            isSpinning={isGrabbing}
            error={grabError}
            onPress={onGrabPress}
          >
            {translate('GrabRelease')}
          </SpinnerErrorButton>
        </div>
      </ModalFooter>

      <SelectSeriesModal
        isOpen={selectModalOpen === 'series'}
        modalTitle={modalTitle}
        onSeriesSelect={onSeriesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectVolumeModal
        isOpen={selectModalOpen === 'volume'}
        modalTitle={modalTitle}
        seriesId={seriesId}
        selectedVolumeNumbers={selectedVolumeIds.length ? [] : volumeNumbers}
        selectedWorkIds={selectedVolumeIds}
        editionId={editionId}
        onVolumesSelect={onVolumesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectEditionModal
        isOpen={selectModalOpen === 'edition'}
        choices={choices}
        editionId={editionId}
        ownWorkFileIds={[]}
        ownItemIds={[]}
        isExistingFile={false}
        chapterTerm={series?.chapterTerm}
        modalTitle={modalTitle}
        onEditionSelect={onEditionSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectWorkModal
        isOpen={selectModalOpen === 'work'}
        selectedIds={[guid]}
        seriesId={seriesId}
        isSequential={series?.ordering === 'sequential'}
        volumeNumbers={volumeNumbers}
        volumeIds={selectedVolumeIds}
        selectedDetails={title}
        modalTitle={modalTitle}
        onWorksSelect={onWorksSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectQualityModal
        isOpen={selectModalOpen === 'quality'}
        qualityId={quality ? quality.quality.id : 0}
        proper={quality ? quality.revision.version > 1 : false}
        real={quality ? quality.revision.real > 0 : false}
        revision={quality?.revision}
        modalTitle={modalTitle}
        onQualitySelect={onQualitySelect}
        onModalClose={onSelectModalClose}
      />

      <SelectLanguageModal
        isOpen={selectModalOpen === 'language'}
        languageIds={languages ? languages.map((l) => l.id) : []}
        modalTitle={modalTitle}
        onLanguagesSelect={onLanguagesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectDownloadClientModal
        isOpen={selectModalOpen === 'downloadClient'}
        protocol={protocol}
        modalTitle={modalTitle}
        onDownloadClientSelect={onDownloadClientSelect}
        onModalClose={onSelectModalClose}
      />
    </ModalContent>
  );
}

export default OverrideMatchModalContent;
