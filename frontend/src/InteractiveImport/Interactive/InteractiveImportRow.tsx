import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import Icon from 'Components/Icon';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableRowCellButton from 'Components/Table/Cells/TableRowCellButton';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import Column from 'Components/Table/Column';
import TableRow from 'Components/Table/TableRow';
import Popover from 'Components/Tooltip/Popover';
import { icons, kinds, tooltipPositions } from 'Helpers/Props';
import SelectEditionModal from 'InteractiveImport/Edition/SelectEditionModal';
import useChangeEdition from 'InteractiveImport/Edition/useChangeEdition';
import SelectIndexerFlagsModal from 'InteractiveImport/IndexerFlags/SelectIndexerFlagsModal';
import InteractiveImport from 'InteractiveImport/InteractiveImport';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectQualityModal from 'InteractiveImport/Quality/SelectQualityModal';
import SelectReleaseGroupModal from 'InteractiveImport/ReleaseGroup/SelectReleaseGroupModal';
import ReleaseType from 'InteractiveImport/ReleaseType';
import SelectReleaseTypeModal from 'InteractiveImport/ReleaseType/SelectReleaseTypeModal';
import SelectSeriesModal from 'InteractiveImport/Series/SelectSeriesModal';
import { useUpdateInteractiveImportItem } from 'InteractiveImport/useInteractiveImport';
import {
  getChapterVolumeIds,
  getItemEditionId,
  getVolumeLabel,
  getVolumeWorks,
  getWorkVolumeNumbers,
  VolumeSelection,
} from 'InteractiveImport/Volume/getVolumeSelection';
import SelectVolumeModal from 'InteractiveImport/Volume/SelectVolumeModal';
import SelectWorkModal from 'InteractiveImport/Work/SelectWorkModal';
import { SelectedWork } from 'InteractiveImport/Work/SelectWorkModalContent';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import { getEditionName } from 'Series/Edit/getEditionOptions';
import Series from 'Series/Series';
import { useSingleSeries } from 'Series/useSeries';
import { CustomFormat } from 'Settings/CustomFormats/CustomFormats/useCustomFormats';
import { SelectStateInputProps } from 'typings/props';
import Rejection from 'typings/Rejection';
import formatBytes from 'Utilities/Number/formatBytes';
import formatCustomFormatScore from 'Utilities/Number/formatCustomFormatScore';
import translate from 'Utilities/String/translate';
import ChapterFormats from 'Work/ChapterFormats';
import formatWorkNumber from 'Work/formatWorkNumber';
import { isWithoutWorkNumber } from 'Work/getChapterLabel';
import { getEditionChoices } from 'Work/getEditionSource';
import getReleaseTypeName from 'Work/getReleaseTypeName';
import IndexerFlags from 'Work/IndexerFlags';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import WorkLanguages from 'Work/WorkLanguages';
import WorkQuality from 'Work/WorkQuality';
import { getWorkTerm } from 'Work/workTerms';
import getSeriesMatchCell from './getSeriesMatchCell';
import InteractiveImportRowCellPlaceholder from './InteractiveImportRowCellPlaceholder';
import styles from './InteractiveImportRow.module.css';

type SelectType =
  | 'series'
  | 'volume'
  | 'edition'
  | 'work'
  | 'releaseGroup'
  | 'quality'
  | 'language'
  | 'indexerFlags'
  | 'releaseType';

type SelectedChangeProps = SelectStateInputProps & {
  hasWorkFileId: boolean;
};

interface InteractiveImportRowProps
  extends Pick<InteractiveImport, 'seriesMatch'> {
  id: number;
  allowSeriesChange: boolean;
  relativePath: string;
  series?: Series;
  volumeNumber?: number;
  editionId?: number;
  works?: Work[];
  releaseGroup?: string;
  quality?: QualityModel;
  languages?: Language[];
  size: number;
  releaseType: ReleaseType;
  customFormats?: CustomFormat[];
  customFormatScore?: number;
  indexerFlags: number;
  rejections: Rejection[];
  columns: Column[];
  workFileId?: number;
  isChapterPart?: boolean;
  chapterPart?: number;
  chapterPartTotal?: number;
  isReprocessing?: boolean;
  modalTitle: string;
  onReprocessItems: (ids: number[]) => void;
  onSelectedChange(result: SelectedChangeProps): void;
  onValidRowChange(id: number, isValid: boolean): void;
}

function InteractiveImportRow(props: InteractiveImportRowProps) {
  const {
    id,
    allowSeriesChange,
    relativePath,
    series,
    volumeNumber,
    editionId: keptEditionId,
    works = [],
    quality,
    languages,
    releaseGroup,
    size,
    releaseType,
    customFormats = [],
    customFormatScore,
    indexerFlags,
    rejections,
    isChapterPart,
    chapterPart,
    chapterPartTotal,
    isReprocessing,
    modalTitle,
    workFileId,
    columns,
    onReprocessItems,
    onSelectedChange,
    onValidRowChange,
  } = props;

  const { useIsSelected } = useSelect<InteractiveImport>();
  const isSelected = useIsSelected(id);
  const { updateInteractiveImportItem } = useUpdateInteractiveImportItem();
  const changeEdition = useChangeEdition();
  const currentSeries = useSingleSeries(series?.id) ?? series;
  const { data: allWorks } = useWorks(
    { seriesId: series?.id },
    { isShared: false }
  );

  const volumeWorks = useMemo(() => getVolumeWorks(works), [works]);
  const chapterWorks = useMemo(
    () => works.filter(({ kind }) => kind !== 'volume'),
    [works]
  );
  const editionId = getItemEditionId(currentSeries, works, keptEditionId);
  const choices = useMemo(
    () =>
      currentSeries && volumeWorks.length
        ? getEditionChoices(
            currentSeries,
            allWorks,
            volumeWorks.map(({ id }) => id)
          )
        : [],
    [currentSeries, allWorks, volumeWorks]
  );
  const edition = choices.find((choice) => choice.edition.id === editionId);
  const selectedVolumeIds = useMemo(
    () =>
      volumeWorks.length
        ? volumeWorks.map(({ id }) => id)
        : getChapterVolumeIds(
            currentSeries,
            allWorks,
            chapterWorks.map(({ id }) => id),
            editionId
          ),
    [currentSeries, allWorks, volumeWorks, chapterWorks, editionId]
  );
  const volumeNumbers = useMemo(
    () =>
      isWithoutWorkNumber(works)
        ? undefined
        : getWorkVolumeNumbers(works, volumeNumber),
    [works, volumeNumber]
  );

  const isSeriesColumnVisible = useMemo(
    () => columns.find((c) => c.name === 'series')?.isVisible ?? false,
    [columns]
  );
  const isEditionColumnVisible = useMemo(
    () => columns.find((c) => c.name === 'edition')?.isVisible ?? false,
    [columns]
  );
  const isIndexerFlagsColumnVisible = useMemo(
    () => columns.find((c) => c.name === 'indexerFlags')?.isVisible ?? false,
    [columns]
  );

  const [selectModalOpen, setSelectModalOpen] = useState<SelectType | null>(
    null
  );

  useEffect(
    () => {
      if (
        allowSeriesChange &&
        series &&
        works.length &&
        quality &&
        languages &&
        size > 0
      ) {
        onSelectedChange({
          id,
          hasWorkFileId: !!workFileId,
          value: true,
          shiftKey: false,
        });
      }
    },
    // eslint-disable-next-line react-hooks/exhaustive-deps
    []
  );

  useEffect(() => {
    const isValid = !!(series && works.length && quality && languages);

    if (isSelected && !isValid) {
      onValidRowChange(id, false);
    } else {
      onValidRowChange(id, true);
    }
  }, [id, series, works, quality, languages, isSelected, onValidRowChange]);

  const handleSelectedChange = useCallback(
    (result: SelectStateInputProps) => {
      onSelectedChange({
        ...result,
        hasWorkFileId: !!workFileId,
      });
    },
    [workFileId, onSelectedChange]
  );

  const selectRowAfterChange = useCallback(() => {
    if (!isSelected) {
      onSelectedChange({
        id,
        hasWorkFileId: !!workFileId,
        value: true,
        shiftKey: false,
      });
    }
  }, [id, workFileId, isSelected, onSelectedChange]);

  const onSelectModalClose = useCallback(() => {
    setSelectModalOpen(null);
  }, [setSelectModalOpen]);

  const onSelectSeriesPress = useCallback(() => {
    setSelectModalOpen('series');
  }, [setSelectModalOpen]);

  const onSeriesSelect = useCallback(
    (series: Series) => {
      updateInteractiveImportItem(id, {
        series,
        volumeNumber: undefined,
        editionId: undefined,
        works: [],
      });

      onReprocessItems([id]);
      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectVolumePress = useCallback(() => {
    setSelectModalOpen('volume');
  }, [setSelectModalOpen]);

  const onVolumeSelect = useCallback(
    ({ volumeNumbers, editionId, works }: VolumeSelection) => {
      updateInteractiveImportItem(id, {
        volumeNumber: volumeNumbers[0],
        editionId,
        works,
      });

      onReprocessItems([id]);
      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectEditionPress = useCallback(() => {
    setSelectModalOpen('edition');
  }, [setSelectModalOpen]);

  const onEditionSelect = useCallback(
    (newEditionId: number) => {
      if (!currentSeries) {
        return;
      }

      const changedIds = changeEdition(
        [{ id, works, workFileId }],
        currentSeries,
        allWorks,
        newEditionId
      );

      onReprocessItems(changedIds);
      setSelectModalOpen(null);
      selectRowAfterChange();

      changedIds
        .filter((changedId) => changedId !== id)
        .forEach((changedId) =>
          onSelectedChange({
            id: changedId,
            hasWorkFileId: true,
            value: true,
            shiftKey: false,
          })
        );
    },
    [
      id,
      currentSeries,
      works,
      workFileId,
      allWorks,
      changeEdition,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
      onSelectedChange,
    ]
  );

  const onSelectWorkPress = useCallback(() => {
    setSelectModalOpen('work');
  }, [setSelectModalOpen]);

  const onWorksSelect = useCallback(
    (selectedWorks: SelectedWork[]) => {
      const works = selectedWorks[0].works;
      updateInteractiveImportItem(id, { works, editionId });
      onReprocessItems([id]);

      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      editionId,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectReleaseGroupPress = useCallback(() => {
    setSelectModalOpen('releaseGroup');
  }, [setSelectModalOpen]);

  const onReleaseGroupSelect = useCallback(
    (releaseGroup: string) => {
      updateInteractiveImportItem(id, { releaseGroup });
      onReprocessItems([id]);

      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectQualityPress = useCallback(() => {
    setSelectModalOpen('quality');
  }, [setSelectModalOpen]);

  const onQualitySelect = useCallback(
    (quality: QualityModel) => {
      updateInteractiveImportItem(id, { quality });
      onReprocessItems([id]);

      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectLanguagePress = useCallback(() => {
    setSelectModalOpen('language');
  }, [setSelectModalOpen]);

  const onLanguagesSelect = useCallback(
    (languages: Language[]) => {
      updateInteractiveImportItem(id, { languages });
      onReprocessItems([id]);

      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectReleaseTypePress = useCallback(() => {
    setSelectModalOpen('releaseType');
  }, [setSelectModalOpen]);

  const onReleaseTypeSelect = useCallback(
    (releaseType: ReleaseType) => {
      updateInteractiveImportItem(id, { releaseType });
      onReprocessItems([id]);

      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const onSelectIndexerFlagsPress = useCallback(() => {
    setSelectModalOpen('indexerFlags');
  }, [setSelectModalOpen]);

  const onIndexerFlagsSelect = useCallback(
    (indexerFlags: number) => {
      updateInteractiveImportItem(id, { indexerFlags });
      onReprocessItems([id]);

      setSelectModalOpen(null);
      selectRowAfterChange();
    },
    [
      id,
      updateInteractiveImportItem,
      onReprocessItems,
      setSelectModalOpen,
      selectRowAfterChange,
    ]
  );

  const seriesTitle = series ? series.title : '';
  const isWithoutNumber = isWithoutWorkNumber(works);
  const isSequential = series?.ordering === 'sequential';

  const volumeLabel = volumeWorks.length
    ? volumeWorks.map((work) => getVolumeLabel(currentSeries, work)).join(', ')
    : volumeNumber;

  const chapterInfo = chapterWorks.map((work) => {
    return (
      <div key={work.id}>
        {formatWorkNumber(work, false, series?.chapterTerm, seriesTitle)}

        {work.title ? ` - ${work.title}` : ''}

        {isChapterPart && chapterPart
          ? ` (${translate('ChapterPart')} ${
              chapterPartTotal
                ? `${chapterPart}/${chapterPartTotal}`
                : chapterPart
            })`
          : ''}
      </div>
    );
  });

  const showSeriesPlaceholder = isSelected && !series;
  const showChapterNumbersPlaceholder =
    isSelected && !!series && !isReprocessing && !works.length;
  const showReleaseGroupPlaceholder = isSelected && !releaseGroup;
  const showQualityPlaceholder = isSelected && !quality;
  const showLanguagePlaceholder = isSelected && !languages;
  const showIndexerFlagsPlaceholder = isSelected && !indexerFlags;

  return (
    <TableRow>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      <TableRowCell className={styles.relativePath} title={relativePath}>
        {relativePath}
      </TableRowCell>

      {isSeriesColumnVisible ? (
        <TableRowCellButton
          isDisabled={!allowSeriesChange}
          title={getSeriesMatchCell(props).title}
          onPress={onSelectSeriesPress}
        >
          {showSeriesPlaceholder ? (
            <InteractiveImportRowCellPlaceholder />
          ) : (
            `${seriesTitle}${getSeriesMatchCell(props).suffix}`
          )}
        </TableRowCellButton>
      ) : null}

      <TableRowCellButton
        isDisabled={!series}
        title={series ? translate('ClickToChangeVolume') : undefined}
        onPress={onSelectVolumePress}
      >
        {isWithoutNumber && !volumeWorks.length ? null : volumeLabel}

        {isReprocessing && volumeNumber == null && !volumeWorks.length ? (
          <LoadingIndicator className={styles.reprocessing} size={20} />
        ) : null}
      </TableRowCellButton>

      {isEditionColumnVisible ? (
        <TableRowCellButton
          isDisabled={choices.length < 2}
          title={
            choices.length < 2 ? undefined : translate('ClickToChangeEdition')
          }
          onPress={onSelectEditionPress}
        >
          {edition
            ? getEditionName(edition.edition, series?.chapterTerm)
            : null}
        </TableRowCellButton>
      ) : null}

      <TableRowCellButton
        isDisabled={!series}
        title={
          series
            ? translate('ClickToChangeChapters', {
                kind: getWorkTerm(
                  'chapter',
                  series.chapterTerm
                ).pluralLowercase(),
              })
            : undefined
        }
        onPress={onSelectWorkPress}
      >
        {showChapterNumbersPlaceholder ? (
          <InteractiveImportRowCellPlaceholder />
        ) : (
          chapterInfo
        )}
      </TableRowCellButton>

      <TableRowCellButton
        title={translate('ClickToChangeReleaseGroup')}
        onPress={onSelectReleaseGroupPress}
      >
        {showReleaseGroupPlaceholder ? (
          <InteractiveImportRowCellPlaceholder isOptional={true} />
        ) : (
          releaseGroup
        )}
      </TableRowCellButton>

      <TableRowCellButton
        className={styles.quality}
        title={translate('ClickToChangeQuality')}
        onPress={onSelectQualityPress}
      >
        {showQualityPlaceholder && <InteractiveImportRowCellPlaceholder />}

        {!showQualityPlaceholder && !!quality && (
          <WorkQuality className={styles.label} quality={quality} />
        )}
      </TableRowCellButton>

      <TableRowCellButton
        className={styles.languages}
        title={translate('ClickToChangeLanguage')}
        onPress={onSelectLanguagePress}
      >
        {showLanguagePlaceholder && <InteractiveImportRowCellPlaceholder />}

        {!showLanguagePlaceholder && !!languages && (
          <WorkLanguages className={styles.label} languages={languages} />
        )}
      </TableRowCellButton>

      <TableRowCell>{formatBytes(size)}</TableRowCell>

      <TableRowCellButton
        title={translate('ClickToChangeReleaseType')}
        onPress={onSelectReleaseTypePress}
      >
        {getReleaseTypeName(releaseType)}
      </TableRowCellButton>

      <TableRowCell>
        {customFormats?.length ? (
          <Popover
            anchor={formatCustomFormatScore(
              customFormatScore,
              customFormats.length
            )}
            title={translate('CustomFormats')}
            body={
              <div className={styles.customFormatTooltip}>
                <ChapterFormats formats={customFormats} />
              </div>
            }
            position={tooltipPositions.LEFT}
          />
        ) : null}
      </TableRowCell>

      {isIndexerFlagsColumnVisible ? (
        <TableRowCellButton
          title={translate('ClickToChangeIndexerFlags')}
          onPress={onSelectIndexerFlagsPress}
        >
          {showIndexerFlagsPlaceholder ? (
            <InteractiveImportRowCellPlaceholder isOptional={true} />
          ) : (
            <>
              {indexerFlags ? (
                <Popover
                  anchor={<Icon name={icons.FLAG} />}
                  isAnchorFocusable={false}
                  title={translate('IndexerFlags')}
                  body={<IndexerFlags indexerFlags={indexerFlags} />}
                  position={tooltipPositions.LEFT}
                />
              ) : null}
            </>
          )}
        </TableRowCellButton>
      ) : null}

      <TableRowCell>
        {rejections.length ? (
          <Popover
            anchor={<Icon name={icons.DANGER} kind={kinds.DANGER} />}
            title={translate('ReleaseRejected')}
            body={
              <ul>
                {rejections.map((rejection, index) => {
                  return <li key={index}>{rejection.message}</li>;
                })}
              </ul>
            }
            position={tooltipPositions.LEFT}
            canFlip={false}
          />
        ) : null}
      </TableRowCell>

      <SelectSeriesModal
        isOpen={selectModalOpen === 'series'}
        modalTitle={modalTitle}
        onSeriesSelect={onSeriesSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectVolumeModal
        isOpen={selectModalOpen === 'volume'}
        seriesId={series?.id}
        selectedVolumeNumbers={
          volumeNumber == null || selectedVolumeIds.length ? [] : [volumeNumber]
        }
        selectedWorkIds={selectedVolumeIds}
        editionId={editionId}
        modalTitle={modalTitle}
        onVolumesSelect={onVolumeSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectEditionModal
        isOpen={selectModalOpen === 'edition'}
        choices={choices}
        editionId={editionId}
        ownWorkFileIds={workFileId ? [workFileId] : []}
        ownItemIds={[id]}
        isExistingFile={!!workFileId}
        chapterTerm={series?.chapterTerm}
        modalTitle={modalTitle}
        onEditionSelect={onEditionSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectWorkModal
        isOpen={selectModalOpen === 'work'}
        selectedIds={[id]}
        seriesId={series?.id}
        isSequential={isSequential}
        volumeNumbers={volumeNumbers}
        volumeIds={selectedVolumeIds}
        selectedDetails={relativePath}
        modalTitle={modalTitle}
        onWorksSelect={onWorksSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectReleaseGroupModal
        isOpen={selectModalOpen === 'releaseGroup'}
        releaseGroup={releaseGroup ?? ''}
        modalTitle={modalTitle}
        onReleaseGroupSelect={onReleaseGroupSelect}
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

      <SelectReleaseTypeModal
        isOpen={selectModalOpen === 'releaseType'}
        releaseType={releaseType ?? 'unknown'}
        modalTitle={modalTitle}
        onReleaseTypeSelect={onReleaseTypeSelect}
        onModalClose={onSelectModalClose}
      />

      <SelectIndexerFlagsModal
        isOpen={selectModalOpen === 'indexerFlags'}
        indexerFlags={indexerFlags ?? 0}
        modalTitle={modalTitle}
        onIndexerFlagsSelect={onIndexerFlagsSelect}
        onModalClose={onSelectModalClose}
      />
    </TableRow>
  );
}

export default InteractiveImportRow;
