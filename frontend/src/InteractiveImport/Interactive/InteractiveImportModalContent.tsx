import { cloneDeep, without } from 'lodash';
import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { create } from 'zustand';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import SelectInput, { SelectInputOption } from 'Components/Form/SelectInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import SpinnerButton from 'Components/Link/SpinnerButton';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import Menu from 'Components/Menu/Menu';
import MenuButton from 'Components/Menu/MenuButton';
import MenuContent from 'Components/Menu/MenuContent';
import SelectedMenuItem from 'Components/Menu/SelectedMenuItem';
import ConfirmModal from 'Components/Modal/ConfirmModal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Column from 'Components/Table/Column';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import usePrevious from 'Helpers/Hooks/usePrevious';
import { align, icons, kinds, scrollDirections } from 'Helpers/Props';
import BulkSelectEditionModal from 'InteractiveImport/Edition/BulkSelectEditionModal';
import useHasEditionChoices from 'InteractiveImport/Edition/useHasEditionChoices';
import ImportMode from 'InteractiveImport/ImportMode';
import SelectIndexerFlagsModal from 'InteractiveImport/IndexerFlags/SelectIndexerFlagsModal';
import InteractiveImport, {
  InteractiveImportCommandOptions,
} from 'InteractiveImport/InteractiveImport';
import {
  InteractiveImportOptionsStore,
  interactiveImportOptionsStore,
} from 'InteractiveImport/interactiveImportOptionsStore';
import SelectLanguageModal from 'InteractiveImport/Language/SelectLanguageModal';
import SelectQualityModal from 'InteractiveImport/Quality/SelectQualityModal';
import SelectReleaseGroupModal from 'InteractiveImport/ReleaseGroup/SelectReleaseGroupModal';
import ReleaseType from 'InteractiveImport/ReleaseType';
import SelectReleaseTypeModal from 'InteractiveImport/ReleaseType/SelectReleaseTypeModal';
import SelectSeriesModal from 'InteractiveImport/Series/SelectSeriesModal';
import useInteractiveImport, {
  useReprocessInteractiveImportItems,
  useUpdateInteractiveImportItem,
  useUpdateInteractiveImportItems,
} from 'InteractiveImport/useInteractiveImport';
import {
  getItemEditionId,
  getWorkVolumeNumbers,
  VolumeSelection,
} from 'InteractiveImport/Volume/getVolumeSelection';
import SelectVolumeModal from 'InteractiveImport/Volume/SelectVolumeModal';
import useItemsVolumeIds from 'InteractiveImport/Volume/useItemsVolumeIds';
import SelectWorkModal from 'InteractiveImport/Work/SelectWorkModal';
import { SelectedWork } from 'InteractiveImport/Work/SelectWorkModalContent';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import Series from 'Series/Series';
import useSeries from 'Series/useSeries';
import { SortCallback } from 'typings/callbacks';
import { CheckInputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import hasDifferentItems from 'Utilities/Object/hasDifferentItems';
import translate from 'Utilities/String/translate';
import { isWithoutWorkNumber } from 'Work/getChapterLabel';
import { getWorkTerm } from 'Work/workTerms';
import { useDeleteWorkFiles, useUpdateWorkFiles } from 'WorkFile/useWorkFiles';
import { WorkFile } from 'WorkFile/WorkFile';
import InteractiveImportRow from './InteractiveImportRow';
import styles from './InteractiveImportModalContent.module.css';

type SelectType =
  | 'select'
  | 'series'
  | 'volume'
  | 'edition'
  | 'work'
  | 'releaseGroup'
  | 'quality'
  | 'language'
  | 'indexerFlags'
  | 'releaseType';

// TODO: This feels janky to do, but not sure of a better way currently
type OnSelectedChangeCallback = React.ComponentProps<
  typeof InteractiveImportRow
>['onSelectedChange'];

const COLUMNS = [
  {
    name: 'relativePath',
    label: () => translate('RelativePath'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'series',
    label: () => translate('SeriesSingular'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'volume',
    label: () => translate('Volume'),
    isVisible: true,
  },
  {
    name: 'edition',
    label: () => translate('Edition'),
    isVisible: true,
  },
  {
    name: 'chapters',
    label: () => translate('Chapters'),
    isVisible: true,
  },
  {
    name: 'releaseGroup',
    label: () => translate('ReleaseGroup'),
    isVisible: true,
  },
  {
    name: 'quality',
    label: () => translate('Quality'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'languages',
    label: () => translate('Languages'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'size',
    label: () => translate('Size'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'releaseType',
    label: () => translate('ReleaseType'),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'customFormats',
    label: React.createElement(Icon, {
      name: icons.INTERACTIVE,
      title: () => translate('CustomFormatScore'),
    }),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'indexerFlags',
    label: React.createElement(Icon, {
      name: icons.FLAG,
      title: () => translate('IndexerFlags'),
    }),
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'rejections',
    label: React.createElement(Icon, {
      name: icons.DANGER,
      kind: kinds.DANGER,
      title: () => translate('Rejections'),
    }),
    isSortable: true,
    isVisible: true,
  },
];

const importModeOptions: SelectInputOption[] = [
  {
    key: 'chooseImportMode',
    value: () => translate('ChooseImportMode'),
    disabled: true,
  },
  {
    key: 'move',
    value: () => translate('MoveFiles'),
  },
  {
    key: 'copy',
    value: () => translate('HardlinkCopyFiles'),
  },
];

function isSameWorkFile(
  file: InteractiveImport,
  originalFile?: InteractiveImport
) {
  const { series, volumeNumber, works } = file;

  if (!originalFile) {
    return false;
  }

  if (!originalFile.series || series?.id !== originalFile.series.id) {
    return false;
  }

  if (volumeNumber !== originalFile.volumeNumber) {
    return false;
  }

  return !hasDifferentItems(originalFile.works, works);
}

const filterExistingFilesStore = create<boolean>(() => false);

export interface InteractiveImportModalContentProps {
  downloadIds?: string[];
  seriesId?: number;
  volumeWorkId?: number;
  volumeNumber?: number;
  showSeries?: boolean;
  allowSeriesChange?: boolean;
  showDelete?: boolean;
  showImportMode?: boolean;
  showFilterExistingFiles?: boolean;
  title?: string;
  folder?: string;
  sortKey?: string;
  sortDirection?: string;
  optionsStore?: InteractiveImportOptionsStore;
  modalTitle: string;
  onModalClose(): void;
}

function InteractiveImportModalContentInner(
  props: InteractiveImportModalContentProps
) {
  const {
    downloadIds,
    seriesId,
    volumeWorkId,
    volumeNumber,
    allowSeriesChange = true,
    showSeries = true,
    showFilterExistingFiles = false,
    showDelete = false,
    showImportMode = true,
    title,
    folder,
    optionsStore = interactiveImportOptionsStore,
    modalTitle,
    onModalClose,
  } = props;

  const filterExistingFiles = filterExistingFilesStore((state) => state);
  const [reprocessingItems, setReprocessingItems] = useState<Set<number>>(
    new Set()
  );

  const {
    isFetching,
    isFetched: isPopulated,
    error,
    data,
    originalItems,
  } = useInteractiveImport(
    {
      downloadIds,
      seriesId,
      volumeWorkId,
      volumeNumber,
      folder,
      filterExistingFiles,
    },
    optionsStore
  );

  const { sortKey, sortDirection, importMode } = optionsStore.useOptions();

  const { updateInteractiveImportItem } = useUpdateInteractiveImportItem();
  const { updateInteractiveImportItems } = useUpdateInteractiveImportItems();

  const { reprocessInteractiveImportItems, isReprocessing } =
    useReprocessInteractiveImportItems();

  const wasReprocessing = usePrevious(isReprocessing);

  const items = data;

  const { isDeleting, deleteWorkFiles, deleteError } = useDeleteWorkFiles();

  const { updateWorkFiles } = useUpdateWorkFiles();

  const [invalidRowsSelected, setInvalidRowsSelected] = useState<number[]>([]);
  const [withoutWorkFileIdRowsSelected, setWithoutWorkFileIdRowsSelected] =
    useState<number[]>([]);
  const [selectModalOpen, setSelectModalOpen] = useState<SelectType | null>(
    null
  );
  const [isConfirmDeleteModalOpen, setIsConfirmDeleteModalOpen] =
    useState(false);
  const [interactiveImportErrorMessage, setInteractiveImportErrorMessage] =
    useState<string | null>(null);
  const previousIsDeleting = usePrevious(isDeleting);
  const executeCommand = useExecuteCommand();

  const {
    allSelected,
    allUnselected,
    selectAll,
    unselectAll,
    toggleSelected,
    useSelectedIds,
  } = useSelect<InteractiveImport>();

  const { seriesMap } = useSeries();

  const showEdition = useHasEditionChoices(items, seriesMap);

  const columns: Column[] = useMemo(() => {
    const result: Column[] = cloneDeep(COLUMNS);

    if (!showSeries) {
      const seriesColumn = result.find((c) => c.name === 'series');

      if (seriesColumn) {
        seriesColumn.isVisible = false;
      }
    }

    if (!showEdition) {
      const editionColumn = result.find((c) => c.name === 'edition');

      if (editionColumn) {
        editionColumn.isVisible = false;
      }
    }

    const chapterTerms = [
      ...new Set(items.map(({ series }) => series?.chapterTerm)),
    ];

    if (chapterTerms.length === 1) {
      const chaptersColumn = result.find((c) => c.name === 'chapters');

      if (chaptersColumn) {
        chaptersColumn.label = () =>
          getWorkTerm('chapter', chapterTerms[0]).plural();
      }
    }

    const showIndexerFlags = items.some((item) => item.indexerFlags);

    if (!showIndexerFlags) {
      const indexerFlagsColumn = result.find((c) => c.name === 'indexerFlags');

      if (indexerFlagsColumn) {
        indexerFlagsColumn.isVisible = false;
      }
    }

    return result;
  }, [showSeries, showEdition, items]);

  const selectedIds = useSelectedIds();
  const selectedItems = useMemo(
    () => items.filter(({ id }) => selectedIds.includes(id)),
    [items, selectedIds]
  );
  const selectedVolumeIds = useItemsVolumeIds(
    selectedItems,
    selectModalOpen === 'work'
  );

  const bulkSelectOptions = useMemo(() => {
    const { volumeSelectDisabled, workSelectDisabled, editionSelectDisabled } =
      items.reduce(
        (acc, item) => {
          if (!selectedIds.includes(item.id)) {
            return acc;
          }

          const volumeNumber = item.volumeNumber ?? null;

          acc.volumeSelectDisabled ||=
            !item.series ||
            (acc.hasSelected && item.series.id !== acc.lastSeriesId);
          acc.editionSelectDisabled ||=
            !item.works.some(({ kind }) => kind === 'volume') ||
            (acc.hasSelected && item.series?.id !== acc.lastSeriesId);
          acc.lastSeriesId = item.series?.id;
          acc.workSelectDisabled ||=
            !item.series ||
            (acc.hasSelected && volumeNumber !== acc.lastSelectedVolume);
          acc.lastSelectedVolume = volumeNumber;
          acc.hasSelected = true;

          return acc;
        },
        {
          volumeSelectDisabled: false,
          workSelectDisabled: false,
          editionSelectDisabled: false,
          lastSeriesId: undefined as number | undefined,
          lastSelectedVolume: null as number | null,
          hasSelected: false,
        }
      );

    const chapterTerms = [
      ...new Set(
        items
          .filter(({ id }) => selectedIds.includes(id))
          .map(({ series }) => series?.chapterTerm)
      ),
    ];

    const options: SelectInputOption[] = [
      {
        key: 'select',
        value: translate('SelectDropdown'),
        disabled: true,
      },
      {
        key: 'volume',
        value: translate('SelectVolume'),
        disabled: volumeSelectDisabled,
      },
      {
        key: 'edition',
        value: translate('SelectEdition'),
        disabled: editionSelectDisabled,
      },
      {
        key: 'work',
        value: translate('SelectChapters', {
          kind: getWorkTerm(
            'chapter',
            chapterTerms.length === 1 ? chapterTerms[0] : undefined
          ).plural(),
        }),
        disabled: workSelectDisabled,
      },
      {
        key: 'quality',
        value: translate('SelectQuality'),
      },
      {
        key: 'releaseGroup',
        value: translate('SelectReleaseGroup'),
      },
      {
        key: 'language',
        value: translate('SelectLanguage'),
      },
      {
        key: 'indexerFlags',
        value: translate('SelectIndexerFlags'),
      },
      {
        key: 'releaseType',
        value: translate('SelectReleaseType'),
      },
    ];

    if (allowSeriesChange) {
      options.splice(1, 0, {
        key: 'series',
        value: translate('SelectSeries'),
      });
    }

    return options;
  }, [allowSeriesChange, items, selectedIds]);

  const { totalDeleteWorkFileCount, totalDeleteWorkFileSize } = useMemo(() => {
    return items.reduce(
      (acc, item) => {
        if (selectedIds.indexOf(item.id) > -1 && item.workFileId) {
          acc.totalDeleteWorkFileCount++;
          acc.totalDeleteWorkFileSize += item.size;
        }

        return acc;
      },
      {
        totalDeleteWorkFileCount: 0,
        totalDeleteWorkFileSize: 0,
      }
    );
  }, [items, selectedIds]);

  useEffect(() => {
    if (!isDeleting && previousIsDeleting && !deleteError) {
      onModalClose();
    }
  }, [previousIsDeleting, isDeleting, deleteError, onModalClose]);

  const handleSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const handleSelectedChange = useCallback<OnSelectedChangeCallback>(
    ({ id, value, hasWorkFileId, shiftKey = false }) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });

      setWithoutWorkFileIdRowsSelected(
        hasWorkFileId || !value
          ? without(withoutWorkFileIdRowsSelected, id as number)
          : [...withoutWorkFileIdRowsSelected, id as number]
      );
    },
    [
      withoutWorkFileIdRowsSelected,
      setWithoutWorkFileIdRowsSelected,
      toggleSelected,
    ]
  );

  const handleValidRowChange = useCallback(
    (id: number, isValid: boolean) => {
      if (isValid && invalidRowsSelected.includes(id)) {
        setInvalidRowsSelected(without(invalidRowsSelected, id));
      } else if (!isValid && !invalidRowsSelected.includes(id)) {
        setInvalidRowsSelected([...invalidRowsSelected, id]);
      }
    },
    [invalidRowsSelected, setInvalidRowsSelected]
  );

  const handleDeleteSelectedPress = useCallback(() => {
    setIsConfirmDeleteModalOpen(true);
  }, [setIsConfirmDeleteModalOpen]);

  const handleConfirmDelete = useCallback(() => {
    setIsConfirmDeleteModalOpen(false);

    const workFileIds = items.reduce((acc: number[], item) => {
      if (selectedIds.indexOf(item.id) > -1 && item.workFileId) {
        acc.push(item.workFileId);
      }

      return acc;
    }, []);

    deleteWorkFiles({ workFileIds });
  }, [items, selectedIds, setIsConfirmDeleteModalOpen, deleteWorkFiles]);

  const handleConfirmDeleteModalClose = useCallback(() => {
    setIsConfirmDeleteModalOpen(false);
  }, [setIsConfirmDeleteModalOpen]);

  const handleImportSelectedPress = useCallback(() => {
    const finalImportMode =
      downloadIds || !showImportMode ? 'auto' : importMode;

    const existingFiles: Partial<WorkFile>[] = [];
    const files: InteractiveImportCommandOptions[] = [];

    if (finalImportMode === 'chooseImportMode') {
      setInteractiveImportErrorMessage(
        translate('InteractiveImportNoImportMode')
      );

      return;
    }

    const seenWorkParts = new Map<number, (number | null)[]>();
    let hasDuplicateWorks = false;
    let duplicateChapterTerm = '';

    items.forEach((item) => {
      const isSelected = selectedIds.indexOf(item.id) > -1;

      if (isSelected) {
        const {
          downloadId,
          series,
          works,
          releaseGroup,
          quality,
          languages,
          indexerFlags,
          workFileId,
          releaseType,
        } = item;

        if (!series) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoSeries')
          );
          return;
        }

        if (!works || !works.length) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoWork', {
              kind: getWorkTerm(
                'chapter',
                series.chapterTerm
              ).pluralLowercase(),
            })
          );
          return;
        }

        if (!quality) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoQuality')
          );
          return;
        }

        if (!languages) {
          setInteractiveImportErrorMessage(
            translate('InteractiveImportNoLanguage')
          );
          return;
        }

        if (!hasDuplicateWorks) {
          const itemPart = item.isChapterPart ? item.chapterPart ?? null : null;

          for (const work of works) {
            const seenParts = seenWorkParts.get(work.id) ?? [];
            const hasAlreadySeen = seenParts.some(
              (part) => part === null || itemPart === null || part === itemPart
            );

            seenWorkParts.set(work.id, [...seenParts, itemPart]);

            if (hasAlreadySeen) {
              hasDuplicateWorks = true;
              duplicateChapterTerm = series.chapterTerm ?? '';
              return;
            }
          }
        }

        setInteractiveImportErrorMessage(null);

        if (workFileId) {
          const originalItem = originalItems.find((i) => i.id === item.id);

          if (isSameWorkFile(item, originalItem)) {
            existingFiles.push({
              id: workFileId,
              releaseGroup,
              quality,
              languages,
              indexerFlags,
              releaseType,
            });

            return;
          }
        }

        files.push({
          path: item.path,
          folderName: item.folderName,
          seriesId: series.id,
          workIds: works.map((e) => e.id),
          releaseGroup,
          quality,
          languages,
          indexerFlags,
          releaseType,
          downloadId,
          workFileId,
        });
      }
    });

    if (hasDuplicateWorks) {
      setInteractiveImportErrorMessage(
        translate('InteractiveImportDuplicateWorks', {
          kind: getWorkTerm('chapter', duplicateChapterTerm).pluralLowercase(),
        })
      );

      return;
    }

    let shouldClose = false;

    if (existingFiles.length) {
      updateWorkFiles(existingFiles);

      shouldClose = true;
    }

    if (files.length) {
      executeCommand({
        name: CommandNames.ManualImport,
        files,
        importMode: finalImportMode,
        priority: 'high',
      });

      shouldClose = true;
    }

    if (shouldClose) {
      onModalClose();
    }
  }, [
    downloadIds,
    showImportMode,
    importMode,
    items,
    originalItems,
    selectedIds,
    onModalClose,
    executeCommand,
    updateWorkFiles,
  ]);

  const handleSetInteractiveImportMode = useCallback(
    ({ importMode }: { importMode: ImportMode }) => {
      optionsStore.setOption('importMode', importMode);
    },
    [optionsStore]
  );

  const handleSortPress = useCallback<SortCallback>(
    (sortKey, sortDirection) => {
      optionsStore.setSort({ sortKey, sortDirection });
    },
    [optionsStore]
  );

  const handleFilterExistingFilesChange = useCallback(
    (value: string | undefined) => {
      const filter = value !== 'all';
      filterExistingFilesStore.setState(filter);
    },
    []
  );

  const handleImportModeChange = useCallback<
    ({ value }: { value: string }) => void
  >(
    ({ value }) => {
      handleSetInteractiveImportMode({ importMode: value as ImportMode });
    },
    [handleSetInteractiveImportMode]
  );

  const handleSelectModalSelect = useCallback<
    ({ value }: { value: string }) => void
  >(
    ({ value }) => {
      setSelectModalOpen(value as SelectType);
    },
    [setSelectModalOpen]
  );

  const handleSelectModalClose = useCallback(() => {
    setSelectModalOpen(null);
  }, [setSelectModalOpen]);

  const handleReprocessItems = useCallback(
    (ids: number[]) => {
      setReprocessingItems((prev) => {
        const newSet = new Set(prev);

        ids.forEach((id) => newSet.add(id));

        return newSet;
      });

      reprocessInteractiveImportItems(ids);
    },
    [reprocessInteractiveImportItems]
  );

  const handleSeriesSelect = useCallback(
    (series: Series) => {
      const updates = {
        series,
        volumeNumber: undefined,
        editionId: undefined,
        works: [],
      };

      updateInteractiveImportItems(selectedIds, updates);

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleEditionChange = useCallback(
    (ids: number[]) => {
      handleReprocessItems(ids);
      items
        .filter(({ id }) => ids.includes(id) && !selectedIds.includes(id))
        .forEach(({ id, workFileId }) =>
          handleSelectedChange({
            id,
            hasWorkFileId: !!workFileId,
            value: true,
            shiftKey: false,
          })
        );
    },
    [items, selectedIds, handleReprocessItems, handleSelectedChange]
  );

  const handleVolumeSelect = useCallback(
    (_: VolumeSelection, pick: (editionId?: number) => VolumeSelection) => {
      items
        .filter(({ id }) => selectedIds.includes(id))
        .forEach((item) => {
          const { volumeNumbers, editionId, works } = pick(
            getItemEditionId(
              item.series && seriesMap.get(item.series.id),
              item.works ?? [],
              item.editionId
            )
          );

          updateInteractiveImportItem(item.id, {
            volumeNumber: volumeNumbers[0],
            editionId,
            works,
          });
        });
      handleReprocessItems(selectedIds);

      setSelectModalOpen(null);
    },
    [
      items,
      seriesMap,
      selectedIds,
      setSelectModalOpen,
      updateInteractiveImportItem,
      handleReprocessItems,
    ]
  );

  const handleWorksSelect = useCallback(
    (selectedWorks: SelectedWork[]) => {
      selectedWorks.forEach(({ id, works }) => {
        const item = items.find((i) => i.id === id);
        const editionId = getItemEditionId(
          item?.series && seriesMap.get(item.series.id),
          item?.works ?? [],
          item?.editionId
        );

        updateInteractiveImportItem(id, { works, editionId });
      });

      const selectedIds = selectedWorks.map(({ id }) => id);
      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      items,
      seriesMap,
      updateInteractiveImportItem,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleReleaseGroupSelect = useCallback(
    (releaseGroup: string) => {
      updateInteractiveImportItems(selectedIds, { releaseGroup });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleLanguagesSelect = useCallback(
    (newLanguages: Language[]) => {
      updateInteractiveImportItems(selectedIds, { languages: newLanguages });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleQualitySelect = useCallback(
    (quality: QualityModel) => {
      updateInteractiveImportItems(selectedIds, { quality });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleIndexerFlagsSelect = useCallback(
    (indexerFlags: number) => {
      updateInteractiveImportItems(selectedIds, { indexerFlags });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const handleReleaseTypeSelect = useCallback(
    (releaseType: string) => {
      updateInteractiveImportItems(selectedIds, {
        releaseType: releaseType as ReleaseType,
      });

      handleReprocessItems(selectedIds);
      setSelectModalOpen(null);
    },
    [
      selectedIds,
      updateInteractiveImportItems,
      setSelectModalOpen,
      handleReprocessItems,
    ]
  );

  const orderedSelectedIds = items.reduce((acc: number[], file) => {
    if (selectedIds.includes(file.id)) {
      acc.push(file.id);
    }

    return acc;
  }, []);

  const selectedItem = selectedIds.length
    ? items.find((file) => file.id === selectedIds[0])
    : null;

  const errorMessage = getErrorMessage(
    error,
    translate('InteractiveImportLoadError')
  );

  useEffect(() => {
    if (!isReprocessing && wasReprocessing) {
      setReprocessingItems(new Set());
    }
  }, [isReprocessing, wasReprocessing]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {modalTitle} - {title || folder}
      </ModalHeader>

      <ModalBody scrollDirection={scrollDirections.BOTH}>
        {showFilterExistingFiles ? (
          <div className={styles.filterContainer}>
            <Menu alignMenu={align.RIGHT}>
              <MenuButton>
                <Icon name={icons.FILTER} size={22} />

                <div className={styles.filterText}>
                  {filterExistingFiles
                    ? translate('UnmappedFilesOnly')
                    : translate('AllFiles')}
                </div>
              </MenuButton>

              <MenuContent>
                <SelectedMenuItem
                  name="all"
                  isSelected={!filterExistingFiles}
                  onPress={handleFilterExistingFilesChange}
                >
                  {translate('AllFiles')}
                </SelectedMenuItem>

                <SelectedMenuItem
                  name="new"
                  isSelected={filterExistingFiles}
                  onPress={handleFilterExistingFilesChange}
                >
                  {translate('UnmappedFilesOnly')}
                </SelectedMenuItem>
              </MenuContent>
            </Menu>
          </div>
        ) : null}

        {isFetching ? <LoadingIndicator /> : null}

        {error ? <div>{errorMessage}</div> : null}

        {isPopulated && !!items.length && !isFetching && !isFetching ? (
          <Table
            columns={columns}
            horizontalScroll={true}
            selectAll={true}
            allSelected={allSelected}
            allUnselected={allUnselected}
            sortKey={sortKey}
            sortDirection={sortDirection}
            onSortPress={handleSortPress}
            onSelectAllChange={handleSelectAllChange}
          >
            <TableBody>
              {items.map((item) => {
                return (
                  <InteractiveImportRow
                    key={item.id}
                    {...item}
                    allowSeriesChange={allowSeriesChange}
                    columns={columns}
                    modalTitle={modalTitle}
                    isReprocessing={reprocessingItems.has(item.id)}
                    onReprocessItems={handleReprocessItems}
                    onSelectedChange={handleSelectedChange}
                    onValidRowChange={handleValidRowChange}
                  />
                );
              })}
            </TableBody>
          </Table>
        ) : null}

        {isPopulated && !items.length && !isFetching
          ? translate('InteractiveImportNoFilesFound')
          : null}
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.leftButtons}>
          {showDelete ? (
            <SpinnerButton
              className={styles.deleteButton}
              kind={kinds.DANGER}
              isSpinning={isDeleting}
              isDisabled={
                !selectedIds.length || !!withoutWorkFileIdRowsSelected.length
              }
              onPress={handleDeleteSelectedPress}
            >
              {translate('Delete')}
            </SpinnerButton>
          ) : null}

          {!downloadIds && showImportMode ? (
            <SelectInput
              className={styles.importMode}
              name="importMode"
              value={importMode}
              values={importModeOptions}
              onChange={handleImportModeChange}
            />
          ) : null}

          <SelectInput
            className={styles.bulkSelect}
            name="select"
            value="select"
            values={bulkSelectOptions}
            isDisabled={!selectedIds.length}
            onChange={handleSelectModalSelect}
          />
        </div>

        <div className={styles.rightButtons}>
          {interactiveImportErrorMessage ? (
            <span className={styles.errorMessage}>
              {interactiveImportErrorMessage}
            </span>
          ) : null}

          <Button onPress={onModalClose}>Cancel</Button>

          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selectedIds.length || !!invalidRowsSelected.length}
            onPress={handleImportSelectedPress}
          >
            {folder ? translate('Apply') : translate('Import')}
          </Button>
        </div>
      </ModalFooter>

      <SelectSeriesModal
        isOpen={selectModalOpen === 'series'}
        modalTitle={modalTitle}
        onSeriesSelect={handleSeriesSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectVolumeModal
        isOpen={selectModalOpen === 'volume'}
        seriesId={selectedItem?.series?.id}
        editionId={getItemEditionId(
          selectedItem?.series && seriesMap.get(selectedItem.series.id),
          selectedItem?.works ?? [],
          selectedItem?.editionId
        )}
        modalTitle={modalTitle}
        onVolumesSelect={handleVolumeSelect}
        onModalClose={handleSelectModalClose}
      />

      <BulkSelectEditionModal
        isOpen={selectModalOpen === 'edition'}
        items={selectedItems}
        modalTitle={modalTitle}
        onReprocessItems={handleEditionChange}
        onModalClose={handleSelectModalClose}
      />

      <SelectWorkModal
        isOpen={selectModalOpen === 'work'}
        selectedIds={orderedSelectedIds}
        seriesId={selectedItem?.series?.id}
        volumeNumbers={
          !selectedItem || isWithoutWorkNumber(selectedItem.works)
            ? undefined
            : getWorkVolumeNumbers(
                selectedItem.works,
                selectedItem.volumeNumber
              )
        }
        volumeIds={selectedVolumeIds}
        isSequential={selectedItem?.series?.ordering === 'sequential'}
        modalTitle={modalTitle}
        onWorksSelect={handleWorksSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectReleaseGroupModal
        isOpen={selectModalOpen === 'releaseGroup'}
        releaseGroup=""
        modalTitle={modalTitle}
        onReleaseGroupSelect={handleReleaseGroupSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectLanguageModal
        isOpen={selectModalOpen === 'language'}
        languageIds={[0]}
        modalTitle={modalTitle}
        onLanguagesSelect={handleLanguagesSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectQualityModal
        isOpen={selectModalOpen === 'quality'}
        qualityId={0}
        proper={false}
        real={false}
        modalTitle={modalTitle}
        onQualitySelect={handleQualitySelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectIndexerFlagsModal
        isOpen={selectModalOpen === 'indexerFlags'}
        indexerFlags={0}
        modalTitle={modalTitle}
        onIndexerFlagsSelect={handleIndexerFlagsSelect}
        onModalClose={handleSelectModalClose}
      />

      <SelectReleaseTypeModal
        isOpen={selectModalOpen === 'releaseType'}
        releaseType="unknown"
        modalTitle={modalTitle}
        onReleaseTypeSelect={handleReleaseTypeSelect}
        onModalClose={handleSelectModalClose}
      />

      <ConfirmModal
        isOpen={isConfirmDeleteModalOpen}
        kind={kinds.DANGER}
        title={translate('DeleteSelectedWorkFiles')}
        message={
          <>
            <div>{translate('DeleteSelectedWorkFilesHelpText')}</div>

            <div className={styles.deleteFilesMessage}>
              {translate('DeleteSelectedWorkFilesCount', {
                episodeFileCount: totalDeleteWorkFileCount,
                size: formatBytes(totalDeleteWorkFileSize),
              })}
            </div>
          </>
        }
        confirmLabel={translate('Delete')}
        onConfirm={handleConfirmDelete}
        onCancel={handleConfirmDeleteModalClose}
      />
    </ModalContent>
  );
}

function InteractiveImportModalContent(
  props: InteractiveImportModalContentProps
) {
  const filterExistingFiles = filterExistingFilesStore((state) => state);

  const {
    downloadIds,
    seriesId,
    volumeWorkId,
    volumeNumber,
    folder,
    optionsStore = interactiveImportOptionsStore,
  } = props;

  const { data } = useInteractiveImport(
    {
      downloadIds,
      seriesId,
      volumeWorkId,
      volumeNumber,
      folder,
      filterExistingFiles,
    },
    optionsStore
  );

  return (
    <SelectProvider<InteractiveImport> items={data}>
      <InteractiveImportModalContentInner {...props} />
    </SelectProvider>
  );
}

export default InteractiveImportModalContent;
